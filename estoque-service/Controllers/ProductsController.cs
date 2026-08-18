using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using estoque_service.Data;
using estoque_service.Models;

namespace estoque_service.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private static bool _simulateFailure = false;

        public ProductsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult GetAll()
        {
            var products = _context.Products.ToList();

            return Ok(products);
        }

        [HttpPost]
        public IActionResult Create(Product product)
        {
            _context.Products.Add(product);
            _context.SaveChanges();

            return CreatedAtAction(
                nameof(GetAll),
                new { id = product.Id },
                product
            );
        }

        [HttpPost("decrease-stock")]
        public async Task<IActionResult> DecreaseStock(
            [FromBody] DecreaseStockRequest request)
        {
            if (_simulateFailure)
            {
                return StatusCode(500, new
                {
                    message = "Falha simulada no serviço de estoque."
                });
            }

            if (request.Quantity <= 0)
            {
                return BadRequest(new
                {
                    message = "A quantidade deve ser maior que zero."
                });
            }

            var affectedRows =
                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $@"
                        UPDATE Products
                        SET Stock = Stock - {request.Quantity}
                        WHERE Id = {request.ProductId}
                        AND Stock >= {request.Quantity}
                    "
                );

            if (affectedRows == 0)
            {
                var productExists = await _context.Products
                    .AnyAsync(p => p.Id == request.ProductId);

                if (!productExists)
                {
                    return NotFound(new
                    {
                        message = "Produto não encontrado."
                    });
                }

                return BadRequest(new
                {
                    message = "Estoque insuficiente."
                });
            }

            var product = await _context.Products
                .FirstAsync(p => p.Id == request.ProductId);

            return Ok(product);
        }

        [HttpPost("decrease-stock-batch")]
        public async Task<IActionResult> DecreaseStockBatch(
            [FromBody] List<DecreaseStockRequest> requests)
        {
            if (_simulateFailure)
            {
                return StatusCode(500, new
                {
                    message = "Falha simulada no serviço de estoque."
                });
            }

            if (requests == null || requests.Count == 0)
            {
                return BadRequest(new
                {
                    message = "Nenhum produto foi informado."
                });
            }

            if (requests.Any(r => r.Quantity <= 0))
            {
                return BadRequest(new
                {
                    message = "Todas as quantidades devem ser maiores que zero."
                });
            }

            var groupedRequests = requests
                .GroupBy(r => r.ProductId)
                .Select(g => new DecreaseStockRequest
                {
                    ProductId = g.Key,
                    Quantity = g.Sum(x => x.Quantity)
                })
                .ToList();

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                foreach (var request in groupedRequests)
                {
                    var affectedRows =
                        await _context.Database.ExecuteSqlInterpolatedAsync(
                            $@"
                                UPDATE Products
                                SET Stock = Stock - {request.Quantity}
                                WHERE Id = {request.ProductId}
                                AND Stock >= {request.Quantity}
                            "
                        );

                    if (affectedRows == 0)
                    {
                        var productExists = await _context.Products
                            .AnyAsync(p => p.Id == request.ProductId);

                        await transaction.RollbackAsync();

                        if (!productExists)
                        {
                            return NotFound(new
                            {
                                message = $"Produto {request.ProductId} não encontrado."
                            });
                        }

                        return BadRequest(new
                        {
                            message = $"Estoque insuficiente para o produto {request.ProductId}."
                        });
                    }
                }

                await transaction.CommitAsync();

                var productIds = groupedRequests
                    .Select(r => r.ProductId)
                    .ToList();

                var products = await _context.Products
                    .Where(p => productIds.Contains(p.Id))
                    .ToListAsync();

                return Ok(new
                {
                    message = "Estoque atualizado com sucesso.",
                    products
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                return StatusCode(500, new
                {
                    message = "Erro ao atualizar o estoque.",
                    details = ex.Message
                });
            }
        }

        [HttpPost("simulate-failure/on")]
        public IActionResult EnableFailure()
        {
            _simulateFailure = true;

            return Ok(new
            {
                message = "Falha simulada ativada."
            });
        }

        [HttpPost("simulate-failure/off")]
        public IActionResult DisableFailure()
        {
            _simulateFailure = false;

            return Ok(new
            {
                message = "Falha simulada desativada."
            });
        }
    }

    public class DecreaseStockRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }
}
using Microsoft.AspNetCore.Mvc;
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
        public IActionResult DecreaseStock(
            [FromBody] DecreaseStockRequest request)
        {
            if (_simulateFailure)
            {
                return StatusCode(500, new
                {
                    message = "Falha simulada no serviço de estoque."
                });
            }

            var product = _context.Products
                .FirstOrDefault(p => p.Id == request.ProductId);

            if (product == null)
            {
                return NotFound(new
                {
                    message = "Produto não encontrado."
                });
            }

            if (request.Quantity <= 0)
            {
                return BadRequest(new
                {
                    message = "A quantidade deve ser maior que zero."
                });
            }

            if (product.Stock < request.Quantity)
            {
                return BadRequest(new
                {
                    message = "Estoque insuficiente."
                });
            }

            product.Stock -= request.Quantity;

            _context.SaveChanges();

            return Ok(product);
        }

        [HttpPost("decrease-stock-batch")]
        public IActionResult DecreaseStockBatch(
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

            // Agrupa produtos repetidos na mesma nota.
            var groupedRequests = requests
                .GroupBy(r => r.ProductId)
                .Select(g => new DecreaseStockRequest
                {
                    ProductId = g.Key,
                    Quantity = g.Sum(x => x.Quantity)
                })
                .ToList();

            var productIds = groupedRequests
                .Select(r => r.ProductId)
                .ToList();

            var products = _context.Products
                .Where(p => productIds.Contains(p.Id))
                .ToList();

            // Primeiro valida todos os produtos.
            // Nenhum saldo é alterado nesta etapa.
            foreach (var request in groupedRequests)
            {
                var product = products
                    .FirstOrDefault(p => p.Id == request.ProductId);

                if (product == null)
                {
                    return NotFound(new
                    {
                        message = $"Produto {request.ProductId} não encontrado."
                    });
                }

                if (product.Stock < request.Quantity)
                {
                    return BadRequest(new
                    {
                        message = $"Estoque insuficiente para o produto {product.Code}."
                    });
                }
            }

            // Somente depois de todos passarem pela validação
            // os saldos são efetivamente alterados.
            foreach (var request in groupedRequests)
            {
                var product = products
                    .First(p => p.Id == request.ProductId);

                product.Stock -= request.Quantity;
            }

            _context.SaveChanges();

            return Ok(new
            {
                message = "Estoque atualizado com sucesso.",
                products
            });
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
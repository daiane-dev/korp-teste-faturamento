using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using faturamento_service.Data;
using faturamento_service.Models;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;

namespace faturamento_service.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InvoicesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IHttpClientFactory _httpClientFactory;

        private static readonly ConcurrentDictionary<int, SemaphoreSlim>
            _invoiceLocks = new();

        public InvoicesController(
            AppDbContext context,
            IHttpClientFactory httpClientFactory)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public IActionResult GetAll()
        {
            var invoices = _context.Invoices
                .Include(i => i.Items)
                .ToList();

            return Ok(invoices);
        }

        [HttpPost]
        public IActionResult Create(Invoice invoice)
        {
            if (invoice.Items == null || invoice.Items.Count == 0)
            {
                return BadRequest(new
                {
                    message = "A nota fiscal deve possuir pelo menos um produto."
                });
            }

            var hasInvalidItem = invoice.Items.Any(item =>
                item.ProductId <= 0 ||
                item.Quantity <= 0 ||
                string.IsNullOrWhiteSpace(item.ProductCode) ||
                string.IsNullOrWhiteSpace(item.ProductDescription)
            );

            if (hasInvalidItem)
            {
                return BadRequest(new
                {
                    message = "Todos os produtos da nota devem estar preenchidos corretamente."
                });
            }

            // Define automaticamente o próximo número sequencial.
            var lastNumber = _context.Invoices
                .Select(i => (int?)i.Number)
                .Max() ?? 0;

            invoice.Number = lastNumber + 1;
            invoice.Status = "Aberta";

            _context.Invoices.Add(invoice);
            _context.SaveChanges();

            return Ok(invoice);
        }

        [HttpPost("{id}/print")]
        public async Task<IActionResult> Print(int id)
        {
            var invoiceLock = _invoiceLocks.GetOrAdd(
                id,
                _ => new SemaphoreSlim(1, 1)
            );

            await invoiceLock.WaitAsync();

            try
            {
                var invoice = await _context.Invoices
                    .Include(i => i.Items)
                    .FirstOrDefaultAsync(i => i.Id == id);

                if (invoice == null)
                {
                    return NotFound(new
                    {
                        message = "Nota fiscal não encontrada."
                    });
                }

                if (invoice.Status != "Aberta")
                {
                    return BadRequest(new
                    {
                        message = "Apenas notas com status Aberta podem ser impressas."
                    });
                }

                var stockRequests = invoice.Items
                    .Select(item => new
                    {
                        productId = item.ProductId,
                        quantity = item.Quantity
                    })
                    .ToList();

                var json = JsonSerializer.Serialize(stockRequests);

                var content = new StringContent(
                    json,
                    Encoding.UTF8,
                    "application/json"
                );

                var client = _httpClientFactory.CreateClient();

                try
                {
                    var response = await client.PostAsync(
                        "http://localhost:5127/api/Products/decrease-stock-batch",
                        content
                    );

                    if (!response.IsSuccessStatusCode)
                    {
                        var errorMessage =
                            await response.Content.ReadAsStringAsync();

                        return StatusCode(
                            (int)response.StatusCode,
                            new
                            {
                                message = "Erro ao baixar estoque no serviço de estoque.",
                                details = errorMessage
                            }
                        );
                    }
                }
                catch (HttpRequestException ex)
                {
                    return StatusCode(503, new
                    {
                        message = "Serviço de estoque indisponível.",
                        details = ex.Message
                    });
                }

                invoice.Status = "Fechada";

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "Nota impressa com sucesso.",
                    invoice
                });
            }
            finally
            {
                invoiceLock.Release();
            }
        }
    }
}
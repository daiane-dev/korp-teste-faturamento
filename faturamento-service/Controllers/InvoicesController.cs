using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using faturamento_service.Data;
using faturamento_service.Models;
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
            if (invoice.Number <= 0)
            {
                return BadRequest(new
                {
                    message = "O número da nota deve ser maior que zero."
                });
            }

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

            invoice.Status = "Aberta";

            _context.Invoices.Add(invoice);
            _context.SaveChanges();

            return Ok(invoice);
        }

        [HttpPost("{id}/print")]
        public async Task<IActionResult> Print(int id)
        {
            var invoice = _context.Invoices
                .Include(i => i.Items)
                .FirstOrDefault(i => i.Id == id);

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

            var client = _httpClientFactory.CreateClient();

            foreach (var item in invoice.Items)
            {
                var payload = new
                {
                    productId = item.ProductId,
                    quantity = item.Quantity
                };

                var json = JsonSerializer.Serialize(payload);

                var content = new StringContent(
                    json,
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await client.PostAsync(
                    "http://localhost:5127/api/Products/decrease-stock",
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

            invoice.Status = "Fechada";

            _context.SaveChanges();

            return Ok(new
            {
                message = "Nota impressa com sucesso.",
                invoice
            });
        }
    }
}
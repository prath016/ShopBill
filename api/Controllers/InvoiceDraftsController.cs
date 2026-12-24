using Microsoft.AspNetCore.Mvc;
using ShopBill.Api.Ai;

namespace ShopBill.Api.Controllers;

[ApiController]
[Route("api/invoices/draft")]
public class InvoiceDraftsController(InvoiceDrafter drafter, ILogger<InvoiceDraftsController> logger) : ControllerBase
{
    /// <summary>Reads an order message and suggests invoice lines. Saves nothing.</summary>
    [HttpPost]
    public async Task<ActionResult<InvoiceDraft>> Create(DraftInvoiceRequest request, CancellationToken cancel)
    {
        try
        {
            return await drafter.DraftAsync(request.Message, cancel);
        }
        catch (AiUnavailableException ex)
        {
            logger.LogWarning(ex, "Invoice draft failed");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = ex.Message });
        }
    }
}

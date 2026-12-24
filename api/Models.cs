using System.ComponentModel.DataAnnotations;

namespace ShopBill.Api;

public class LoginRequest
{
    [Required] public string UserName { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

public class Product
{
    public int Id { get; set; }
    [Required, StringLength(30)] public string Sku { get; set; } = "";
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [Range(0, 10_000_000)] public decimal Price { get; set; }
    [Range(0, 100)] public decimal GstRate { get; set; }
    [Range(0, int.MaxValue)] public int StockQty { get; set; }
}

public class Customer
{
    public int Id { get; set; }
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [StringLength(20)] public string? Phone { get; set; }
    [EmailAddress, StringLength(150)] public string? Email { get; set; }
    [StringLength(15, MinimumLength = 15)] public string? Gstin { get; set; }
}

public class InvoiceLineRequest
{
    [Range(1, int.MaxValue)] public int ProductId { get; set; }
    [Range(1, 100_000)] public int Qty { get; set; }
}

public class CreateInvoiceRequest
{
    [Range(1, int.MaxValue)] public int CustomerId { get; set; }
    [Required, MinLength(1), MaxLength(100)] public List<InvoiceLineRequest> Lines { get; set; } = [];
}

public record InvoiceSummary(
    int Id, string InvoiceNo, string CustomerName, DateTime CreatedAt, string CreatedBy,
    decimal SubTotal, decimal TaxTotal, decimal GrandTotal);

public record InvoiceLine(
    string ProductName, int Qty, decimal UnitPrice, decimal GstRate, decimal Amount, decimal TaxAmount);

public record InvoiceDetail(InvoiceSummary Invoice, string? CustomerGstin, List<InvoiceLine> Lines);

public class DraftInvoiceRequest
{
    [Required, StringLength(2000)] public string Message { get; set; } = "";
}

public record InvoiceDraftLine(Product Product, int Qty);

/// <summary>A suggestion from the AI. Notes list what the user still has to fix.</summary>
public record InvoiceDraft(int? CustomerId, List<InvoiceDraftLine> Lines, List<string> Notes);

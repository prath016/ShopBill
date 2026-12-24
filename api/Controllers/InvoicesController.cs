using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ShopBill.Api.Data;

namespace ShopBill.Api.Controllers;

[ApiController]
[Route("api/invoices")]
public class InvoicesController(Db db) : ControllerBase
{
    private const string Header = """
        SELECT i.Id, i.InvoiceNo, c.Name, i.CreatedAt, i.CreatedBy, i.SubTotal, i.TaxTotal, i.GrandTotal, c.Gstin
        FROM dbo.Invoices i
        JOIN dbo.Customers c ON c.Id = i.CustomerId
        """;

    [HttpGet]
    public async Task<List<InvoiceSummary>> GetAll()
    {
        await using var connection = await db.OpenAsync();
        await using var command = connection.Command($"{Header} ORDER BY i.Id DESC");
        await using var reader = await command.ExecuteReaderAsync();

        var invoices = new List<InvoiceSummary>();
        while (await reader.ReadAsync())
            invoices.Add(MapHeader(reader));
        return invoices;
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<InvoiceDetail>> Get(int id)
    {
        await using var connection = await db.OpenAsync();
        await using var command = connection.Command(
            $"""
            {Header} WHERE i.Id = @id;
            SELECT ProductName, Qty, UnitPrice, GstRate, Amount, TaxAmount
            FROM dbo.InvoiceItems WHERE InvoiceId = @id ORDER BY Id;
            """,
            ("@id", id));
        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
            return NotFound();
        var header = MapHeader(reader);
        var gstin = reader.IsDBNull(8) ? null : reader.GetString(8);

        var lines = new List<InvoiceLine>();
        await reader.NextResultAsync();
        while (await reader.ReadAsync())
            lines.Add(new InvoiceLine(
                reader.GetString(0), reader.GetInt32(1), reader.GetDecimal(2),
                reader.GetDecimal(3), reader.GetDecimal(4), reader.GetDecimal(5)));

        return new InvoiceDetail(header, gstin, lines);
    }

    /// <summary>Saves the invoice and reduces stock in one database transaction.</summary>
    [HttpPost]
    public async Task<IActionResult> Create(CreateInvoiceRequest request)
    {
        var table = new DataTable();
        table.Columns.Add("ProductId", typeof(int));
        table.Columns.Add("Qty", typeof(int));
        foreach (var line in request.Lines)
            table.Rows.Add(line.ProductId, line.Qty);

        await using var connection = await db.OpenAsync();
        await using var command = new SqlCommand("dbo.CreateInvoice", connection)
        {
            CommandType = CommandType.StoredProcedure
        };
        command.Parameters.AddWithValue("@CustomerId", request.CustomerId);
        command.Parameters.AddWithValue("@CreatedBy", User.FindFirstValue(ClaimTypes.Name));
        command.Parameters.Add(new SqlParameter("@Lines", SqlDbType.Structured)
        {
            TypeName = "dbo.InvoiceLineType",
            Value = table
        });
        var invoiceId = command.Parameters.Add("@InvoiceId", SqlDbType.Int);
        invoiceId.Direction = ParameterDirection.Output;

        try
        {
            await command.ExecuteNonQueryAsync();
        }
        // 50000 and above are the business rules the procedure raises itself.
        catch (SqlException ex) when (ex.Number >= 50000)
        {
            return BadRequest(new { message = ex.Message });
        }

        var id = (int)invoiceId.Value;
        return CreatedAtAction(nameof(Get), new { id }, new { id });
    }

    private static InvoiceSummary MapHeader(SqlDataReader reader) => new(
        reader.GetInt32(0),
        reader.GetString(1),
        reader.GetString(2),
        DateTime.SpecifyKind(reader.GetDateTime(3), DateTimeKind.Utc),
        reader.GetString(4),
        reader.GetDecimal(5),
        reader.GetDecimal(6),
        reader.GetDecimal(7));
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ShopBill.Api.Data;

namespace ShopBill.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController(Db db) : ControllerBase
{
    private const string Columns = "Id, Sku, Name, Price, GstRate, StockQty";

    [HttpGet]
    public async Task<List<Product>> GetAll(string? search)
    {
        await using var connection = await db.OpenAsync();
        await using var command = connection.Command(
            $"""
            SELECT {Columns} FROM dbo.Products
            WHERE IsActive = 1 AND (@search IS NULL OR CHARINDEX(@search, Name) > 0 OR CHARINDEX(@search, Sku) > 0)
            ORDER BY Name
            """,
            ("@search", search));
        await using var reader = await command.ExecuteReaderAsync();

        var products = new List<Product>();
        while (await reader.ReadAsync())
            products.Add(Map(reader));
        return products;
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Product>> Get(int id)
    {
        await using var connection = await db.OpenAsync();
        await using var command = connection.Command(
            $"SELECT {Columns} FROM dbo.Products WHERE Id = @id AND IsActive = 1", ("@id", id));
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : NotFound();
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<Product>> Create(Product product)
    {
        await using var connection = await db.OpenAsync();
        await using var command = connection.Command(
            """
            INSERT dbo.Products (Sku, Name, Price, GstRate, StockQty)
            OUTPUT INSERTED.Id
            VALUES (@sku, @name, @price, @gst, @stock)
            """,
            Parameters(product));
        try
        {
            product.Id = (int)(await command.ExecuteScalarAsync())!;
        }
        catch (SqlException ex) when (ex.IsDuplicate())
        {
            return Conflict(new { message = $"SKU '{product.Sku}' already exists." });
        }
        return CreatedAtAction(nameof(Get), new { id = product.Id }, product);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Product product)
    {
        await using var connection = await db.OpenAsync();
        await using var command = connection.Command(
            """
            UPDATE dbo.Products SET Sku = @sku, Name = @name, Price = @price, GstRate = @gst, StockQty = @stock
            WHERE Id = @id AND IsActive = 1
            """,
            [.. Parameters(product), ("@id", id)]);
        try
        {
            return await command.ExecuteNonQueryAsync() == 0 ? NotFound() : NoContent();
        }
        catch (SqlException ex) when (ex.IsDuplicate())
        {
            return Conflict(new { message = $"SKU '{product.Sku}' already exists." });
        }
    }

    /// <summary>Soft delete, so old invoices keep pointing at a real product.</summary>
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await using var connection = await db.OpenAsync();
        await using var command = connection.Command(
            "UPDATE dbo.Products SET IsActive = 0 WHERE Id = @id AND IsActive = 1", ("@id", id));
        return await command.ExecuteNonQueryAsync() == 0 ? NotFound() : NoContent();
    }

    private static (string, object?)[] Parameters(Product p) =>
        [("@sku", p.Sku.Trim()), ("@name", p.Name.Trim()), ("@price", p.Price), ("@gst", p.GstRate), ("@stock", p.StockQty)];

    private static Product Map(SqlDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        Sku = reader.GetString(1),
        Name = reader.GetString(2),
        Price = reader.GetDecimal(3),
        GstRate = reader.GetDecimal(4),
        StockQty = reader.GetInt32(5)
    };
}

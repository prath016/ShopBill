using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ShopBill.Api.Data;

namespace ShopBill.Api.Controllers;

[ApiController]
[Route("api/customers")]
public class CustomersController(Db db) : ControllerBase
{
    private const string Columns = "Id, Name, Phone, Email, Gstin";

    [HttpGet]
    public async Task<List<Customer>> GetAll(string? search)
    {
        await using var connection = await db.OpenAsync();
        await using var command = connection.Command(
            $"""
            SELECT {Columns} FROM dbo.Customers
            WHERE IsActive = 1 AND (@search IS NULL OR CHARINDEX(@search, Name) > 0 OR CHARINDEX(@search, Phone) > 0)
            ORDER BY Name
            """,
            ("@search", search));
        await using var reader = await command.ExecuteReaderAsync();

        var customers = new List<Customer>();
        while (await reader.ReadAsync())
            customers.Add(Map(reader));
        return customers;
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Customer>> Get(int id)
    {
        await using var connection = await db.OpenAsync();
        await using var command = connection.Command(
            $"SELECT {Columns} FROM dbo.Customers WHERE Id = @id AND IsActive = 1", ("@id", id));
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : NotFound();
    }

    // Staff may add a customer while billing; only Admin may change or remove one.
    [HttpPost]
    public async Task<ActionResult<Customer>> Create(Customer customer)
    {
        await using var connection = await db.OpenAsync();
        await using var command = connection.Command(
            """
            INSERT dbo.Customers (Name, Phone, Email, Gstin)
            OUTPUT INSERTED.Id
            VALUES (@name, @phone, @email, @gstin)
            """,
            Parameters(customer));
        customer.Id = (int)(await command.ExecuteScalarAsync())!;
        return CreatedAtAction(nameof(Get), new { id = customer.Id }, customer);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Customer customer)
    {
        await using var connection = await db.OpenAsync();
        await using var command = connection.Command(
            """
            UPDATE dbo.Customers SET Name = @name, Phone = @phone, Email = @email, Gstin = @gstin
            WHERE Id = @id AND IsActive = 1
            """,
            [.. Parameters(customer), ("@id", id)]);
        return await command.ExecuteNonQueryAsync() == 0 ? NotFound() : NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await using var connection = await db.OpenAsync();
        await using var command = connection.Command(
            "UPDATE dbo.Customers SET IsActive = 0 WHERE Id = @id AND IsActive = 1", ("@id", id));
        return await command.ExecuteNonQueryAsync() == 0 ? NotFound() : NoContent();
    }

    private static (string, object?)[] Parameters(Customer c) =>
        [("@name", c.Name.Trim()), ("@phone", c.Phone), ("@email", c.Email), ("@gstin", c.Gstin)];

    private static Customer Map(SqlDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        Name = reader.GetString(1),
        Phone = reader.IsDBNull(2) ? null : reader.GetString(2),
        Email = reader.IsDBNull(3) ? null : reader.GetString(3),
        Gstin = reader.IsDBNull(4) ? null : reader.GetString(4)
    };
}

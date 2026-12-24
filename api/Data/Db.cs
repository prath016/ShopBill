using Microsoft.Data.SqlClient;

namespace ShopBill.Api.Data;

public class Db(IConfiguration config)
{
    private readonly string _connectionString = config.GetConnectionString("ShopBill")
        ?? throw new InvalidOperationException("Connection string 'ShopBill' is missing.");

    public async Task<SqlConnection> OpenAsync()
    {
        var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        return connection;
    }
}

public static class SqlExtensions
{
    public static SqlCommand Command(this SqlConnection connection, string sql, params (string Name, object? Value)[] parameters)
    {
        var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }

    /// <summary>True when a unique constraint was broken.</summary>
    public static bool IsDuplicate(this SqlException ex) => ex.Number is 2601 or 2627;
}

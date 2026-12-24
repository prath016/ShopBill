using Microsoft.AspNetCore.Identity;

namespace ShopBill.Api.Data;

/// <summary>Creates the demo users from configuration if they do not exist yet.</summary>
public static class UserSeeder
{
    public static async Task SeedAsync(Db db, IConfiguration config)
    {
        var hasher = new PasswordHasher<string>();
        await using var connection = await db.OpenAsync();

        foreach (var section in config.GetSection("SeedUsers").GetChildren())
        {
            var userName = section["UserName"];
            var password = section["Password"];
            var role = section["Role"];
            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password) || role is null)
                continue;

            await using var command = connection.Command(
                """
                IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE UserName = @userName)
                    INSERT dbo.Users (UserName, PasswordHash, Role) VALUES (@userName, @hash, @role);
                """,
                ("@userName", userName),
                ("@hash", hasher.HashPassword(userName, password)),
                ("@role", role));
            await command.ExecuteNonQueryAsync();
        }
    }
}

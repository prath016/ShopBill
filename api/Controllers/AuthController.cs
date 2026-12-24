using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ShopBill.Api.Data;

namespace ShopBill.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(Db db) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        await using var connection = await db.OpenAsync();
        await using var command = connection.Command(
            "SELECT UserName, PasswordHash, Role FROM dbo.Users WHERE UserName = @userName",
            ("@userName", request.UserName));
        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
            return Unauthorized();

        var userName = reader.GetString(0);
        var result = new PasswordHasher<string>()
            .VerifyHashedPassword(userName, reader.GetString(1), request.Password);
        if (result == PasswordVerificationResult.Failed)
            return Unauthorized();

        var role = reader.GetString(2);
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, userName), new Claim(ClaimTypes.Role, role)],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));

        return Ok(new { userName, role });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    public IActionResult Me() =>
        Ok(new { userName = User.Identity!.Name, role = User.FindFirstValue(ClaimTypes.Role) });
}

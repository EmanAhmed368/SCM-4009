

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentalService.Authentication;

namespace RentalService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly JwtTokenService _tokenService;
    private readonly IConfiguration _configuration;
    private readonly JwtSettings _jwtSettings;

    public AuthController(
        JwtTokenService tokenService,
        IConfiguration configuration,
        JwtSettings jwtSettings)
    {
        _tokenService = tokenService;
        _configuration = configuration;
        _jwtSettings = jwtSettings;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest("Username and password are required.");
        }

        string? expectedPassword = request.Username.ToLowerInvariant() switch
        {
            "admin" => _configuration["Auth:AdminPassword"],
            "user" => _configuration["Auth:UserPassword"],
            _ => null
        };

        if (expectedPassword is null ||
            !string.Equals(
                request.Password,
                expectedPassword,
                StringComparison.Ordinal))
        {
            return Unauthorized("Invalid username or password.");
        }

        string role = request.Username.Equals(
            "admin",
            StringComparison.OrdinalIgnoreCase)
                ? "Admin"
                : "User";

        string token = _tokenService.GenerateToken(
            request.Username,
            role);

        return Ok(new
        {
            accessToken = token,
            tokenType = "Bearer",
            expiresInMinutes = _jwtSettings.ExpiryMinutes,
            role
        });
    }
}

public class LoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

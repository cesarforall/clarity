using Clarity.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Clarity.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IConfiguration configuration, ILogger<AuthController> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequest request)
    {
        try
        {
            // Validate Auth0 token
            var auth0Domain = _configuration["Auth0:Domain"];
            var auth0Audience = _configuration["Auth0:Audience"];

            if (string.IsNullOrEmpty(auth0Domain) || string.IsNullOrEmpty(auth0Audience))
            {
                _logger.LogError("Auth0 configuration missing");
                return StatusCode(500, new { error = "Authentication configuration error" });
            }

            var tokenHandler = new JwtSecurityTokenHandler();
            var auth0Token = tokenHandler.ReadJwtToken(request.AuthToken);

            // Extract user ID from Auth0 token
            var userId = auth0Token.Claims.FirstOrDefault(c => c.Type == "sub")?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("No user ID found in Auth0 token");
                return Unauthorized(new { error = "Invalid authentication token" });
            }

            // Generate our own JWT token
            var jwtSecret = _configuration["Jwt:Secret"];
            var jwtIssuer = _configuration["Jwt:Issuer"];
            var jwtAudience = _configuration["Jwt:Audience"];
            var expirationHours = int.Parse(_configuration["Jwt:ExpirationHours"] ?? "24");

            if (string.IsNullOrEmpty(jwtSecret) || jwtSecret.Length < 32)
            {
                _logger.LogError("JWT secret not configured or too short");
                return StatusCode(500, new { error = "Token generation error" });
            }

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(JwtRegisteredClaimNames.Sub, userId),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expiresAt = DateTime.UtcNow.AddHours(expirationHours);

            var token = new JwtSecurityToken(
                issuer: jwtIssuer,
                audience: jwtAudience,
                claims: claims,
                expires: expiresAt,
                signingCredentials: credentials
            );

            var tokenString = tokenHandler.WriteToken(token);

            _logger.LogInformation("User {UserId} logged in successfully", userId);

            return Ok(new LoginResponse
            {
                UserId = userId,
                Token = tokenString,
                ExpiresAt = expiresAt
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login");
            return StatusCode(500, new { error = "An error occurred during authentication" });
        }
    }
}

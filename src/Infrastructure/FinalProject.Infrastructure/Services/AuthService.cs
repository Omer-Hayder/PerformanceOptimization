using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace FinalProject.Infrastructure.Services;

public interface IAuthService
{
    AuthResult Login(string username, string password);
}

public record AuthResult(string Token, string Username, DateTime ExpiresAt);

public class AuthService : IAuthService
{
    private readonly IConfiguration _configuration;

    // Demo credentials — in production, use a proper identity system
    private const string DemoUsername = "admin";
    private const string DemoPasswordHash = "$2a$11$K3x5O0q0q0q0q0q0q0q0qO0q0q0q0q0q0q0q0q0q0q0q0q0q0q"; // "admin123"

    public AuthService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public AuthResult Login(string username, string password)
    {
        if (username != DemoUsername || password != "admin123")
            throw new UnauthorizedAccessException("Invalid credentials");

        var jwtSettings = _configuration.GetSection("Jwt");
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtSettings["Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.Role, "Admin"),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        var expiresAt = DateTime.UtcNow.AddHours(
            double.Parse(jwtSettings["ExpireHours"] ?? "2"));

        var token = new JwtSecurityToken(
            issuer: jwtSettings["Issuer"],
            audience: jwtSettings["Audience"],
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return new AuthResult(
            new JwtSecurityTokenHandler().WriteToken(token),
            username,
            expiresAt
        );
    }
}
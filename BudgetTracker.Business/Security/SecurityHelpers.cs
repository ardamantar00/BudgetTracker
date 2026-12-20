using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BudgetTracker.Entities.Concrete;
using Microsoft.IdentityModel.Tokens;

namespace BudgetTracker.Business.Security;

/// <summary>
/// Şifreleri SHA-256 (64 karakter hex) ile özetler (FR-01.3, NFR-04).
/// </summary>
public static class PasswordHasher
{
    public static string Hash(string password)
    {
        var bytes = Encoding.UTF8.GetBytes(password);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static bool Verify(string password, string storedHash)
    {
        var computed = Hash(password);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computed),
            Encoding.UTF8.GetBytes(storedHash));
    }
}

/// <summary>
/// JWT ayarlarını tutan konfigürasyon sınıfı.
/// </summary>
public class JwtOptions
{
    public string Issuer { get; set; } = "BudgetTracker.Api";
    public string Audience { get; set; } = "BudgetTracker.WebUI";
    public string SecretKey { get; set; } = "BudgetTracker_SuperSecret_JWT_Key_2026_BMB401_Grup5!";
    public int ExpirationMinutes { get; set; } = 720;
}

/// <summary>
/// Oturum açan kullanıcılar için JWT Bearer token üretir.
/// </summary>
public interface IJwtTokenGenerator
{
    string GenerateToken(User user);
}

public class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly JwtOptions _options;

    public JwtTokenGenerator(JwtOptions options)
    {
        _options = options;
    }

    public string GenerateToken(User user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_options.ExpirationMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

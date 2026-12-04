using System.Security.Claims;
using ApiAggregator.Api.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ApiAggregator.Api.Auth;

public class TokenService : ITokenService
{
    private readonly JwtSettings _settings;

    public TokenService(IOptions<JwtSettings> settings)
    {
        _settings = settings.Value;
    }

    // Demo only: a real application would check a user store with hashed passwords.
    public bool IsValidUser(string username, string password)
    {
        return string.Equals(username, _settings.DemoUsername, StringComparison.Ordinal)
            && string.Equals(password, _settings.DemoPassword, StringComparison.Ordinal);
    }

    public LoginResponse CreateToken(string username)
    {
        DateTimeOffset expiresAt = DateTimeOffset.UtcNow.AddMinutes(_settings.ExpiryMinutes);

        SecurityTokenDescriptor descriptor = new SecurityTokenDescriptor
        {
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            Subject = new ClaimsIdentity(CreateClaims(username)),
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = CreateSigningCredentials()
        };

        JsonWebTokenHandler handler = new JsonWebTokenHandler();

        return new LoginResponse
        {
            AccessToken = handler.CreateToken(descriptor),
            ExpiresAt = expiresAt
        };
    }

    private static List<Claim> CreateClaims(string username)
    {
        return new List<Claim>
        {
            // Who the token belongs to
            new Claim(JwtRegisteredClaimNames.Sub, username),
            // Unique id of this token
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
    }

    // HMAC-SHA256 with the shared secret key: the same key signs and validates tokens.
    private SigningCredentials CreateSigningCredentials()
    {
        return new SigningCredentials(_settings.GetSigningKey(), SecurityAlgorithms.HmacSha256);
    }
}

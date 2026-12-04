using ApiAggregator.Api.Auth;
using ApiAggregator.Api.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ApiAggregator.Tests;

public class TokenServiceTests
{
    private readonly JwtSettings _settings = new JwtSettings
    {
        Issuer = "TestIssuer",
        Audience = "TestAudience",
        SigningKey = "test-signing-key-that-is-long-enough-for-hs256",
        ExpiryMinutes = 60,
        DemoUsername = "demo",
        DemoPassword = "demo123"
    };

    [Fact]
    public void IsValidUser_CorrectCredentials_ReturnsTrue()
    {
        TokenService service = CreateService();

        Assert.True(service.IsValidUser("demo", "demo123"));
    }

    [Theory]
    [InlineData("demo", "wrong")]
    [InlineData("someone", "demo123")]
    [InlineData("demo", "DEMO123")]   // passwords are case-sensitive
    [InlineData("", "")]
    public void IsValidUser_WrongCredentials_ReturnsFalse(string username, string password)
    {
        TokenService service = CreateService();

        Assert.False(service.IsValidUser(username, password));
    }

    [Fact]
    public async Task CreateToken_ProducesTokenThatPassesValidation()
    {
        TokenService service = CreateService();

        LoginResponse response = service.CreateToken("demo");
        TokenValidationResult result = await ValidateAsync(response.AccessToken, _settings.GetSigningKey());

        Assert.True(result.IsValid);
        Assert.Equal("demo", result.Claims[JwtRegisteredClaimNames.Sub]);
        Assert.Equal("Bearer", response.TokenType);
    }

    [Fact]
    public async Task CreateToken_ValidatedWithAnotherKey_IsRejected()
    {
        TokenService service = CreateService();
        SymmetricSecurityKey otherKey = new JwtSettings { SigningKey = "a-completely-different-key-also-long-enough" }.GetSigningKey();

        LoginResponse response = service.CreateToken("demo");
        TokenValidationResult result = await ValidateAsync(response.AccessToken, otherKey);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void CreateToken_ExpiresAfterConfiguredMinutes()
    {
        TokenService service = CreateService();
        DateTimeOffset before = DateTimeOffset.UtcNow;

        LoginResponse response = service.CreateToken("demo");

        Assert.InRange(response.ExpiresAt, before.AddMinutes(59), before.AddMinutes(61));
    }

    private TokenService CreateService()
    {
        return new TokenService(Options.Create(_settings));
    }

    // The same checks the API runs on every request (see Program.cs).
    private Task<TokenValidationResult> ValidateAsync(string token, SecurityKey signingKey)
    {
        TokenValidationParameters parameters = new TokenValidationParameters
        {
            ValidIssuer = _settings.Issuer,
            ValidAudience = _settings.Audience,
            IssuerSigningKey = signingKey,
            ValidateLifetime = true
        };

        return new JsonWebTokenHandler().ValidateTokenAsync(token, parameters);
    }
}

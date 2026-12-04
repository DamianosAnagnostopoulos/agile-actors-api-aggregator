using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace ApiAggregator.Api.Auth;

/// <summary>
/// The "Jwt" section of appsettings.json.
/// </summary>
public class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SigningKey { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; }

    // A single demo user, so the API can be tried without a user database.
    public string DemoUsername { get; set; } = string.Empty;
    public string DemoPassword { get; set; } = string.Empty;

    // Used both to sign tokens (TokenService) and to validate them (Program.cs).
    public SymmetricSecurityKey GetSigningKey()
    {
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey));
    }
}

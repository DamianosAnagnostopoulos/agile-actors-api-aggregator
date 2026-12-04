namespace ApiAggregator.Api.Models;

public class LoginResponse
{
    public string AccessToken { get; set; } = string.Empty;

    // Send the token as "Authorization: Bearer {AccessToken}".
    public string TokenType { get; set; } = "Bearer";

    public DateTimeOffset ExpiresAt { get; set; }
}

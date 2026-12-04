using ApiAggregator.Api.Models;

namespace ApiAggregator.Api.Auth;

public interface ITokenService
{
    bool IsValidUser(string username, string password);

    LoginResponse CreateToken(string username);
}

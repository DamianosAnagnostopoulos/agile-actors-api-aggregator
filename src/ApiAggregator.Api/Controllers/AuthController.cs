using ApiAggregator.Api.Auth;
using ApiAggregator.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiAggregator.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly ITokenService _tokenService;

    public AuthController(ITokenService tokenService)
    {
        _tokenService = tokenService;
    }

    // Anyone can call login; it is how a client gets a token in the first place.
    [AllowAnonymous]
    [HttpPost("login")]
    public ActionResult<LoginResponse> Login(LoginRequest request)
    {
        if (!_tokenService.IsValidUser(request.Username, request.Password))
        {
            return Unauthorized();
        }

        LoginResponse response = _tokenService.CreateToken(request.Username);
        return Ok(response);
    }
}

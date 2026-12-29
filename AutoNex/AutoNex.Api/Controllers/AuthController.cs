using AutoNex.Api.Dtos;
using AutoNex.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AutoNex.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;

    public AuthController(AuthService auth)
    {
        _auth = auth;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthDtos.AuthResponse>> Register(
        [FromBody] AuthDtos.RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _auth.RegisterCustomerAsync(request, cancellationToken);
        return result.Response is null
            ? BadRequest(new { message = result.Error })
            : Ok(result.Response);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthDtos.AuthResponse>> Login(
        [FromBody] AuthDtos.LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _auth.LoginAsync(request, cancellationToken);
        return result.Response is null
            ? Unauthorized(new { message = result.Error })
            : Ok(result.Response);
    }
}

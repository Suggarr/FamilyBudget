using FamilyBudget.Application.Dtos.Auth;
using FamilyBudget.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FamilyBudget.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TokenAuthController : Controller
{
    private readonly IAuthService _authService;
    
    public TokenAuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest loginRequest,  CancellationToken ct = default)
    {
        var tokens = await _authService.LoginAsync(loginRequest, ct);
        if (tokens is null)
        {
            return Unauthorized("Incorrect email or password.");
        }

        return Ok(
            new TokenPairResponse(
                tokens.AccessToken.Token,
                tokens.RefreshToken.Token
            )
        );
    }
    
    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest refreshRequest, CancellationToken ct = default)
    {
        var newTokens = await _authService.RefreshTokensAsync(refreshRequest.RefreshToken, ct);
        if (newTokens is null)
        {
            return Unauthorized("Log in to your account again.");
        }

        return Ok(
            new TokenPairResponse(
                newTokens.AccessToken.Token,
                newTokens.RefreshToken.Token
            )
        );
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> LogOut([FromBody] RefreshRequest refreshRequest, CancellationToken ct = default)
    {
        await _authService.LogOutAsync(refreshRequest.RefreshToken, ct);
        return Ok("Log out successfully.");
    }
    
    
}
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FamilyBudget.Application.Dtos.Auth;

namespace FamilyBudget.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService) 
    {
        _authService = authService;
    }
    
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var accountId = await _authService.RegisterAsync(request, cancellationToken);
            return Ok(new { AccountId = accountId });
        }
        catch (EmailAlreadyRegisteredException)
        {
            return Conflict("Email is already registered.");
        }
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest loginRequest, CancellationToken ct = default)
    {
        var tokens = await _authService.LoginAsync(loginRequest, ct);
        if (tokens is null)
        {
            return Unauthorized("Incorrect email or password.");
        }

        return Ok(tokens);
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
        
        return Ok(newTokens);
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> LogOut([FromBody] RefreshRequest refreshRequest, CancellationToken ct = default)
    {
        await _authService.LogOutAsync(refreshRequest.RefreshToken, ct);
        return Ok("Log out successfully.");
    }
}

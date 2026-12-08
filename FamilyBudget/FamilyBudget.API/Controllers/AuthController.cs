using FamilyBudget.API.Authentication;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FamilyBudget.Application.Dtos.Auth;
using Microsoft.AspNetCore.Antiforgery;

namespace FamilyBudget.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly CookieService _cookieService;

    public AuthController(IAuthService authService, CookieService cookieService) 
    {
        _authService = authService;
        _cookieService = cookieService;
    }
    
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct = default)
    {
        try
        {
            var accountId = await _authService.RegisterAsync(request, ct);
            return Ok(new { AccountId = accountId });
        }
        catch (EmailAlreadyRegisteredException)
        {
            return Conflict("Email is already registered.");
        }
    }
    
    [AllowAnonymous]
    [HttpGet("csrf")]
    public IActionResult GetCsrfToken([FromServices] IAntiforgery antiforgery)
    {
        var token = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new
        {
            requestToken = token.RequestToken,
        });
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest loginRequest,
        [FromServices] IAntiforgery antiforgery,
        CancellationToken ct = default
    )
    {
        var isCsrfTokenValid = await IsCsrfTokenValidAsync(antiforgery);
        if (!isCsrfTokenValid)
        {
            return BadRequest("Invalid Csrf token");
        }
        
        var tokens = await _authService.LoginAsync(loginRequest, ct);
        if (tokens is null)
        {
            return Unauthorized("Incorrect email or password.");
        }
        
        _cookieService.WriteCookies(Response, tokens.AccessToken, tokens.RefreshToken);

        return NoContent();
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(
        [FromServices] IAntiforgery antiforgery,
        CancellationToken ct = default
    )
    {
        var isCsrfTokenValid = await IsCsrfTokenValidAsync(antiforgery);
        if (!isCsrfTokenValid)
        {
            return BadRequest("Invalid Csrf token");
        }

        if (!Request.Cookies.TryGetValue(CookieService.RefreshTokenCookieName,
                out var refreshToken) ||
            string.IsNullOrWhiteSpace(refreshToken))
        {
            return Unauthorized();
        }

        var newTokens = await _authService.RefreshTokensAsync(refreshToken, ct);
        if (newTokens is null)
        {
            return Unauthorized("Incorrect email or password.");
        }
        
        _cookieService.WriteCookies(Response, newTokens.AccessToken, newTokens.RefreshToken);
        return NoContent();
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> LogOut(
        [FromServices] IAntiforgery antiforgery,
        CancellationToken ct = default
    )
    {
        var isCsrfTokenValid = await IsCsrfTokenValidAsync(antiforgery);
        if (!isCsrfTokenValid)
        {
            return BadRequest("Invalid Csrf token");
        }

        if (Request.Cookies.TryGetValue(CookieService.RefreshTokenCookieName,
                out var refreshToken) &&
            !string.IsNullOrWhiteSpace(refreshToken))
        {
            await _authService.LogOutAsync(refreshToken, ct);
        }
        
        _cookieService.DeleteCookies(Response);
        return NoContent();
    }

    private async Task<bool> IsCsrfTokenValidAsync(
        IAntiforgery antiforgery
    )
    {
        try
        {
            await antiforgery.ValidateRequestAsync(HttpContext);
            return true;
        }
        catch (AntiforgeryValidationException)
        {
            return false;
        }
    }
}

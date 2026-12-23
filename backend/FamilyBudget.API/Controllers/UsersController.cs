using FamilyBudget.Application.Dtos.Balances;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FamilyBudget.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    public UsersController(IUserService userService)
    {
        _userService = userService;
    }
    
    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser(CancellationToken ct)
    {
        var accountId = User?.FindFirst("sub")?.Value;
        if (!Guid.TryParse(accountId, out Guid accountIdResult))
        {
            return Unauthorized();
        }
        
        var user = await _userService.GetByIdAsync(accountIdResult, ct);

        return user is not null ? Ok(user) : NotFound();
    }
    
    [HttpPut("me/balance")]
    public async Task<IActionResult> SetBalance(SetNewBalanceDto setNewBalanceDto, CancellationToken ct)
    {
        var accountId = User?.FindFirst("sub")?.Value;
        if (!Guid.TryParse(accountId, out Guid accountIdResult))
        {
            return Unauthorized();
        }

        var result = await _userService
            .SetBalanceAsync(accountIdResult, setNewBalanceDto.NewBalance, ct);

        if (result.IsFailure)
        {
            return result.Error switch
            {
                SetBalanceError.UserNotFound =>
                    NotFound("User not found."),
                SetBalanceError.InvalidBalance =>
                    BadRequest("Invalid balance."),
                SetBalanceError.BalanceConflict =>
                    Conflict("The balance has changed. Please refresh and try again"),
                _ => StatusCode(500)
            };
        }
        return NoContent();
    }
}
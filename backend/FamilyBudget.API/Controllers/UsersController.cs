using FamilyBudget.API.Authentication;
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
        if (!User.TryGetAccountId(out Guid accountId))
        {
            return Unauthorized();
        }
        
        var user = await _userService.GetByIdAsync(accountId, ct);

        return user is not null ? Ok(user) : NotFound();
    }
    
    [HttpPut("me/balance")]
    public async Task<IActionResult> SetBalance(SetNewBalanceDto setNewBalanceDto, CancellationToken ct)
    {
        if (!User.TryGetAccountId(out Guid accountId))
        {
            return Unauthorized();
        }

        var result = await _userService
            .SetBalanceAsync(accountId, setNewBalanceDto.NewBalance, ct);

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
using FamilyBudget.API.Authentication;
using FamilyBudget.Application.Dtos.Families;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FamilyBudget.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FamiliesController : Controller
{
    private readonly IFamilyInviteService _familyInviteService;
    private readonly IFamilyService _familyService;
    private readonly IUserService _userService;
    
    public FamiliesController(IFamilyInviteService familyInviteService,
        IFamilyService familyService,
        IUserService userService)
    {
        _familyInviteService = familyInviteService;
        _familyService = familyService;
        _userService = userService;
    }
    
    [Authorize]
    [HttpPost("join")]
    public async Task<IActionResult> JoinFamilyByAccountAsync([FromBody] FamilyInviteDto familyInviteDto, CancellationToken ct = default)
    {
        if (!User.TryGetAccountId(out Guid accountId))
        {
            return Unauthorized();
        }
        
        var join = await _familyInviteService
            .JoinFamilyByAccountAsync(familyInviteDto.Code, accountId, ct);
        if (join.IsFailure)
        {
            return join.Error switch
            {
                JoinByInviteError.InviteDoesNotExist => 
                    NotFound("Invite not found."),
                JoinByInviteError.InviteExpired => 
                    StatusCode(410, "Invite has expired."),
                JoinByInviteError.UserInFamily => 
                    Conflict("User already belongs to another family."),
                JoinByInviteError.UserNotFound => 
                    NotFound("User not found."),
                JoinByInviteError.InviteUnavailable => 
                    StatusCode(410, "Invite is no longer available."),
                JoinByInviteError.MembershipConflict => 
                    Conflict("Family membership has been changed."),
                JoinByInviteError.JoinFailed => 
                    BadRequest("Join failed."),
                _ => StatusCode(500)
            };
        }
        
        return NoContent();
    }

    [Authorize]
    [HttpPost("invites")]
    public async Task<IActionResult> CreateFamilyInviteAsync(CancellationToken ct = default)
    {
        if (!User.TryGetAccountId(out Guid accountId))
        {
            return Unauthorized();
        }

        var inviteCode = await _familyInviteService.CreateInviteByAccountAsync(accountId, ct);

        if (inviteCode.IsFailure)
        {
            return inviteCode.Error switch
            {
                CreateInviteError.UserNotFound => 
                    NotFound("User not found."),
                CreateInviteError.UserNotInFamily => 
                    Conflict("User does not have family."),
                _ => StatusCode(500)
            };

        }
        return Ok(new
        {
            code = inviteCode.Value
        });
    }

    [Authorize]
    [HttpGet("current")]
    public async Task<IActionResult> GetCurrentFamily(CancellationToken ct = default)
    {
        if (!User.TryGetAccountId(out Guid accountId))
        {
            return Unauthorized();
        }

        var family = await _familyService.GetByAccountIdAsync(accountId, ct);
        if (family is null)
        {
            return NotFound("User does not belong to a family.");
        }
        
        return Ok(family);
    }
    
    [Authorize]
    [HttpGet("current/members")]
    public async Task<IActionResult> GetCurrentFamilyMembers(CancellationToken ct = default)
    {
        if (!User.TryGetAccountId(out Guid accountId))
        {
            return Unauthorized();
        }

        var users = await _familyService
            .GetActiveByAccountIdAsync(accountId, ct);

        if (users is null)
        {
            return NotFound("User does not belong to a family.");
        }
        return Ok(users);
    }

    [Authorize]
    [HttpPost("current/leave")]
    public async Task<IActionResult> LeaveFamily(CancellationToken ct = default)
    {
        if (!User.TryGetAccountId(out Guid accountId))
        {
            return Unauthorized();
        }
        
        var result = await _userService.LeaveFamilyAsync(accountId, ct);
        if (result.IsFailure)
        {
            return result.Error switch
            {
                LeaveFamilyError.UserNotFound => 
                    NotFound("User not found."),
                LeaveFamilyError.UserNotInFamily =>
                    Conflict("User does not belong to a family."),
                LeaveFamilyError.MembershipConflict =>
                    Conflict("Family membership has changed."),
                _ => StatusCode(500)
            };
        }
        
        return NoContent();
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreateFamily([FromBody] CreateFamilyDto createFamilyDto, CancellationToken ct = default)
    {
        if (!User.TryGetAccountId(out Guid accountId))
        {
            return Unauthorized();
        }

        var result = await _familyService.CreateAsync(createFamilyDto.Name, accountId, ct);
        if (result.IsFailure)
        {
            return result.Error switch
            {
                CreateFamilyError.UserNotFound =>
                    NotFound("User not found."),
                CreateFamilyError.UserAlreadyInFamily =>
                    Conflict("User already belongs to a family."),
                CreateFamilyError.InvalidFamilyName =>
                    BadRequest("Invalid family name."),
                CreateFamilyError.MembershipConflict =>
                    Conflict("Family membership has changed."),
                _ => StatusCode(500)
            };
        }

        return CreatedAtAction(nameof(GetCurrentFamily), new
        {
            Id = result.Value
        });
    } 
}
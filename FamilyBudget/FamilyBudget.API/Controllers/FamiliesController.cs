using System.Security.Claims;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Dtos.Family;
using FamilyBudget.Core.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FamilyBudget.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FamiliesController : Controller
{
    private readonly IFamilyInviteService _familyInviteService;
    
    public FamiliesController(IFamilyInviteService familyInviteService)
    {
        _familyInviteService = familyInviteService;
    }
    
    [Authorize]
    [HttpPost("join")]
    public async Task<IActionResult> JoinFamilyByAccountAsync([FromBody] FamilyInviteDto familyInviteDto, CancellationToken ct = default)
    {
        var accountId = User?.FindFirst("sub")?.Value;
        if (!Guid.TryParse(accountId, out Guid accountIdResult))
        {
            return Unauthorized();
        }
        
        var join = await _familyInviteService
            .JoinFamilyByAccountAsync(familyInviteDto.Code, accountIdResult, ct);
        if (join.IsFailure)
        {
            return join.Error switch
            {
                JoinByInviteError.InviteDoesNotExist => NotFound("Invite not found."),
                JoinByInviteError.InviteExpired => StatusCode(410, "Invite has expired."),
                JoinByInviteError.UserInFamily => Conflict("User already belongs to another family."),
                JoinByInviteError.UserNotFound => NotFound("User not found."),
                JoinByInviteError.InviteUnavailable => StatusCode(410, "Invite is no longer available."),
                JoinByInviteError.MembershipConflict => Conflict("Family membership has been changed."),
                JoinByInviteError.JoinFailed => BadRequest("Join failed."),
                _ => StatusCode(500)
            };
        }
        
        return NoContent();
    }

    [Authorize]
    [HttpPost("invites")]
    public async Task<IActionResult> CreateFamilyInviteAsync(CancellationToken ct = default)
    {
        var accountId = User?.FindFirst("sub")?.Value;
        if (!Guid.TryParse(accountId, out Guid accountIdResult))
        {
            return Unauthorized();
        }

        var inviteCode = await _familyInviteService.CreateInviteByAccountAsync(accountIdResult, ct);

        if (inviteCode.IsFailure)
        {
            return inviteCode.Error switch
            {
                CreateInviteError.UserNotFound => NotFound("User not found."),
                CreateInviteError.UserNotInFamily => Conflict("User does not have family."),
                _ => StatusCode(500)
            };

        }
        return Ok(new
        {
            code = inviteCode.Value
        });
    }
}
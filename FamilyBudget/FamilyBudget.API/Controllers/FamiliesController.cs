using System.Security.Claims;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Dtos.Family;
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
            .JoinFamilyByAccountAsync(familyInviteDto.Сode, accountIdResult, ct);
        if (join.IsFailure)
        {
            return BadRequest(join.Error);
        }
        
        return NoContent();
    }
}
using FamilyBudget.Application.Dtos.Common;
using FamilyBudget.Application.Dtos.Incomes;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FamilyBudget.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class IncomesController : ControllerBase
{
    private readonly IIncomeService _incomeService;

    public IncomesController(IIncomeService incomeService)
    {
        _incomeService = incomeService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateIncome([FromBody] IncomeRequest incomeRequest,
        CancellationToken ct = default)
    {
        var accountId = User?.FindFirst("sub")?.Value;
        if (!Guid.TryParse(accountId, out Guid accountIdResult))
        {
            return Unauthorized();
        }

        var result = await _incomeService.AddAsync(accountIdResult, incomeRequest, ct);
        if (result.IsFailure)
        {
            return result.Error switch
            {
                IncomeError.UserNotFound =>
                    NotFound("User not found."),

                IncomeError.UserNotInFamily =>
                    Conflict("User not in family."),

                IncomeError.InvalidAmount =>
                    BadRequest("Invalid income amount."),

                IncomeError.InvalidSource =>
                    BadRequest("Invalid income source."),

                IncomeError.InvalidDate =>
                    BadRequest("Invalid income date."),

                IncomeError.IncomeConflict =>
                    Conflict("Unable to save the income. Please try again."),

                _ => StatusCode(500)
            };
        }
        
        return StatusCode(StatusCodes.Status201Created, new
        {
            Id = result.Value
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetIncomes([FromQuery] PaginationRequest paginationRequest, CancellationToken ct = default)
    {
        var accountId = User?.FindFirst("sub")?.Value;
        if (!Guid.TryParse(accountId, out Guid accountIdResult))
        {
            return Unauthorized();
        }

        var result = await _incomeService
            .GetPageAsync(accountIdResult, paginationRequest.Page, paginationRequest.PageSize, ct);
        if (result.IsFailure)
        {
            return result.Error switch
            {
                IncomeError.UserNotFound =>
                    NotFound("User not found."),

                IncomeError.UserNotInFamily =>
                    Conflict("User not in family."),

                _ => StatusCode(500)
            };
        }

        return Ok(result.Value);
    }
}
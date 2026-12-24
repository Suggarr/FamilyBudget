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

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetIncome(Guid id, CancellationToken ct = default)
    {
        var accountId = User?.FindFirst("sub")?.Value;
        if (!Guid.TryParse(accountId, out Guid accountIdResult))
        {
            return Unauthorized();
        }

        var income = await _incomeService.GetByIdAsync(accountIdResult, id, ct);

        if (income.IsFailure)
        {
            return income.Error switch
            {
                IncomeError.UserNotFound =>
                    NotFound("User not found."),

                IncomeError.UserNotInFamily =>
                    Conflict("User not in family."),

                IncomeError.IncomeNotFound =>
                    NotFound("Income not found."),

                _ => StatusCode(500)
            };
        }

        return Ok(income.Value);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateIncome(Guid id, [FromBody] IncomeRequest incomeRequest,
        CancellationToken ct = default)
    {
        var accountId = User?.FindFirst("sub")?.Value;
        if (!Guid.TryParse(accountId, out Guid accountIdResult))
        {
            return Unauthorized();
        }

        var result = await _incomeService.UpdateAsync(accountIdResult, id, incomeRequest, ct);
        if (result.IsFailure)
        {
            return result.Error switch
            {
                IncomeError.UserNotFound =>
                    NotFound("User not found."),

                IncomeError.UserNotInFamily =>
                    Conflict("User not in family."),

                IncomeError.IncomeNotFound =>
                    NotFound("Income not found."),

                IncomeError.InvalidAmount =>
                    BadRequest("Invalid income amount."),

                IncomeError.InvalidSource =>
                    BadRequest("Invalid income source."),

                IncomeError.InvalidDate =>
                    BadRequest("Invalid income date."),

                IncomeError.NotEnoughFunds =>
                    Conflict("Insufficient funds."),

                IncomeError.IncomeConflict =>
                    Conflict("Unable to update the income. Please try again."),

                _ => StatusCode(500)
            };
        }

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteIncome(Guid id, CancellationToken ct = default)
    {
        var accountId = User?.FindFirst("sub")?.Value;
        if (!Guid.TryParse(accountId, out Guid accountIdResult))
        {
            return Unauthorized();
        }

        var result = await _incomeService.DeleteAsync(accountIdResult, id, ct);
        if (result.IsFailure)
        {
            return result.Error switch
            {
                IncomeError.UserNotFound =>
                    NotFound("User not found."),

                IncomeError.UserNotInFamily =>
                    Conflict("User not in family."),

                IncomeError.IncomeNotFound =>
                    NotFound("Income not found."),

                IncomeError.NotEnoughFunds =>
                    Conflict("Insufficient funds."),

                IncomeError.IncomeConflict =>
                    Conflict("Unable to delete the income. Please try again."),

                _ => StatusCode(500)
            };
        }

        return NoContent();
    }
}
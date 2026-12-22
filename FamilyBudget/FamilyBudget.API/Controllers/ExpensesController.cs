using FamilyBudget.Application.Dtos.Common;
using FamilyBudget.Application.Dtos.Expenses;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Application.Services;
using FamilyBudget.Core.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FamilyBudget.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ExpensesController : ControllerBase
{
    private readonly IExpenseService _expenseService;
    public ExpensesController(IExpenseService expenseService)
    {
        _expenseService = expenseService;
    }

    [HttpGet("categories")]
    public IActionResult GetCategories()
    {
        var expenseCategories = Enum
            .GetValues<ExpenseCategory>()
            .Select(c => new ExpenseCategoryDto(
                (int)c, c.ToString())
                )
            .ToList();
        
        return Ok(expenseCategories);
    }

    [HttpPost]
    public async Task<IActionResult> CreateExpense([FromBody] ExpenseRequest expenseRequest,
        CancellationToken ct = default)
    {
        var accountId = User?.FindFirst("sub")?.Value;
        if (!Guid.TryParse(accountId, out Guid accountIdResult))
        {
            return Unauthorized();
        }

        var result = await _expenseService.AddAsync(
            accountIdResult,
            expenseRequest,
            ct: ct);

        if (result.IsFailure)
        {
            return result.Error switch
            {
                ExpenseError.UserNotFound =>
                    NotFound("User not found."),

                ExpenseError.UserNotInFamily =>
                    Conflict("User not in family."),

                ExpenseError.InvalidCategory =>
                    BadRequest("Invalid expense category."),

                ExpenseError.InvalidAmount =>
                    BadRequest("Invalid expense amount."),

                ExpenseError.InvalidDescription =>
                    BadRequest("Invalid expense description."),

                ExpenseError.NotEnoughFunds =>
                    Conflict("Insufficient funds."),

                ExpenseError.InvalidDate =>
                    BadRequest("Invalid expense date."),

                ExpenseError.ExpenseConflict =>
                    Conflict("Unable to save the expense. Please try again."),

                _ => StatusCode(500)
            };
        }
        
        return StatusCode(StatusCodes.Status201Created, new
        {
            Id = result.Value
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetExpenses([FromQuery] PaginationRequest paginationRequest, 
        CancellationToken ct = default)
    {
        var accountId = User?.FindFirst("sub")?.Value;
        if (!Guid.TryParse(accountId, out Guid accountIdResult))
        {
            return Unauthorized();
        }

        var result = await _expenseService
            .GetPageAsync(
                accountIdResult,
                paginationRequest.Page,
                paginationRequest.PageSize,
                ct);
        
        if (result.IsFailure)
        {
            return result.Error switch
            {
                ExpenseError.UserNotFound =>
                    NotFound("User not found."),

                ExpenseError.UserNotInFamily =>
                    Conflict("User not in family."),

                _ => StatusCode(500)
            };
        }
        
        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetExpense(Guid id, CancellationToken ct = default)
    {
        var accountId = User?.FindFirst("sub")?.Value;
        if (!Guid.TryParse(accountId, out Guid accountIdResult))
        {
            return Unauthorized();
        }

        var expense = await _expenseService.GetByIdAsync(accountIdResult, id, ct);

        if (expense.IsFailure)
        {
            return expense.Error switch
            {
                ExpenseError.UserNotFound =>
                    NotFound("User not found."),
                ExpenseError.UserNotInFamily =>
                    Conflict("User not in family."),
                ExpenseError.ExpenseNotFound =>
                    NotFound("Expense not found."),
                _ => StatusCode(500)
            };
        }
        
        return Ok(expense.Value);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteExpense(Guid id, CancellationToken ct = default)
    {
        var accountId = User?.FindFirst("sub")?.Value;
        if (!Guid.TryParse(accountId, out Guid accountIdResult))
        {
            return Unauthorized();
        }
        
        var result = await _expenseService.DeleteAsync(accountIdResult, id, ct);
        if (result.IsFailure)
        {
            return result.Error switch
            {
                ExpenseError.UserNotFound =>
                    NotFound("User not found."),
                ExpenseError.UserNotInFamily =>
                    Conflict("User not in family."),
                ExpenseError.ExpenseNotFound =>
                    NotFound("Expense not found."),
                ExpenseError.ExpenseConflict =>
                    Conflict("Unable to delete the expense. Please try again."),

                _ => StatusCode(500)
            };
        }

        return NoContent();
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateExpense(Guid id, [FromBody] ExpenseRequest expenseRequest,
        CancellationToken ct = default)
    {
        var accountId = User?.FindFirst("sub")?.Value;
        if (!Guid.TryParse(accountId, out Guid accountIdResult))
        {
            return Unauthorized();
        }

        var result = await _expenseService.UpdateAsync(accountIdResult, id, expenseRequest, ct);
        if (result.IsFailure)
        {
            return result.Error switch
            {
                ExpenseError.UserNotFound =>
                    NotFound("User not found."),

                ExpenseError.UserNotInFamily =>
                    Conflict("User not in family."),
                
                ExpenseError.ExpenseNotFound =>
                    NotFound("Expense not found."),

                ExpenseError.InvalidCategory =>
                    BadRequest("Invalid expense category."),

                ExpenseError.InvalidAmount =>
                    BadRequest("Invalid expense amount."),

                ExpenseError.InvalidDescription =>
                    BadRequest("Invalid expense description."),

                ExpenseError.NotEnoughFunds =>
                    Conflict("Insufficient funds."),

                ExpenseError.InvalidDate =>
                    BadRequest("Invalid expense date."),

                ExpenseError.ExpenseConflict =>
                    Conflict("Unable to update the expense. Please try again."),

                _ => StatusCode(500)
            };
        }
        
        return NoContent();
    }
}
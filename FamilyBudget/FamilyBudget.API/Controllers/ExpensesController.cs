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
    public async Task<IActionResult> CreateExpense([FromBody] CreateExpenseRequest createExpenseRequest,
        CancellationToken ct = default)
    {
        var accountId = User?.FindFirst("sub")?.Value;
        if (!Guid.TryParse(accountId, out Guid accountIdResult))
        {
            return Unauthorized();
        }

        var result = await _expenseService.AddAsync(
            accountIdResult,
            createExpenseRequest,
            ct: ct);

        if (result.IsFailure)
        {
            return result.Error switch
            {
                CreateExpenseError.UserNotFound =>
                    NotFound("User not found."),

                CreateExpenseError.UserNotInFamily =>
                    Conflict("User not in family."),

                CreateExpenseError.InvalidCategory =>
                    BadRequest("Invalid expense category."),

                CreateExpenseError.InvalidAmount =>
                    BadRequest("Invalid expense amount."),

                CreateExpenseError.InvalidDescription =>
                    BadRequest("Invalid expense description."),

                CreateExpenseError.NotEnoughFunds =>
                    Conflict("Insufficient funds."),

                CreateExpenseError.InvalidDate =>
                    BadRequest("Invalid expense date."),

                CreateExpenseError.ExpenseConflict =>
                    Conflict("Unable to save the expense. Please try again."),

                _ => StatusCode(500)
            };
        }
        
        return StatusCode(StatusCodes.Status201Created, new
        {
            Id = result.Value
        });
    }
}
using System.ComponentModel.DataAnnotations;
using FamilyBudget.Core.Enums;
using FamilyBudget.Core.Models;

namespace FamilyBudget.Application.Dtos.Expenses;

public sealed class CreateExpenseRequest
{
    public required ExpenseCategory Category { get; init; }
    public required decimal Amount  { get; init; }
    [Required]
    [MaxLength(Expense.MAX_DESCRIPTION_LENGTH)]
    public required string Description  { get; init; }
    public required DateTimeOffset Date { get; init; }
}
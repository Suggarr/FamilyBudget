using FamilyBudget.Core.Enums;

namespace FamilyBudget.Application.Dtos.Expenses
{
    public record CreateExpenseDto(
        Guid FamilyId,
        Guid UserId,
        ExpenseCategory Category,
        decimal Amount,
        string Description,
        DateTime Date);
}

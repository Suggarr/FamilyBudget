using FamilyBudget.Core.Enums;

namespace FamilyBudget.Application.Dtos.Expenses
{
    public record ExpenseDto(
        Guid Id,
        Guid FamilyId,
        Guid UserId,
        ExpenseCategory Category,
        decimal Amount,
        string Description,
        DateTime Date);
}

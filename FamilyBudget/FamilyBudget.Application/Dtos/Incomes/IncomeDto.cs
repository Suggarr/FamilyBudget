namespace FamilyBudget.Application.Dtos.Incomes
{
    public record IncomeDto(
        Guid Id,
        Guid FamilyId,
        Guid UserId,
        decimal Amount,
        string Description,
        DateTime Date);
}

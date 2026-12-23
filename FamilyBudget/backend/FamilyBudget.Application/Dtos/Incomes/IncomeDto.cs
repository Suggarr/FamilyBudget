namespace FamilyBudget.Application.Dtos.Incomes
{
    public record IncomeDto(
        Guid Id,
        Guid FamilyId,
        Guid UserId,
        decimal Amount,
        string Source,
        DateTime Date);
}

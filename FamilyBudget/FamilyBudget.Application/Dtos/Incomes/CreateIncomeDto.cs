namespace FamilyBudget.Application.Dtos.Incomes
{
    public record CreateIncomeDto(
        Guid FamilyId,
        Guid UserId,
        decimal Amount,
        string Description,
        DateTime Date);
}

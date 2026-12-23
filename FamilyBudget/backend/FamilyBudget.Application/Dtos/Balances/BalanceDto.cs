namespace FamilyBudget.Application.Dtos.Balances
{
    public record BalanceDto(
        decimal TotalIncome,
        decimal TotalExpense,
        decimal Balance);
}

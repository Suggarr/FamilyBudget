using FamilyBudget.Core.Models;

namespace FamilyBudget.Core.Interfaces;

public interface IFinanceWriter
{
    Task<bool> TryAddIncomeAsync(Income income, CancellationToken ct = default);
    Task DeleteIncomeAsync(Income income, User updatedUser);
    Task<bool> TryAddExpenseAsync(Expense expense, CancellationToken ct = default);
    Task<bool> TryDeleteExpenseAsync(Expense expense, CancellationToken ct = default);
    Task<bool> TryUpdateExpenseAsync(Expense originalExpense, Expense updatedExpense,
        CancellationToken ct = default);
    Task AddSavingsContributionAsync(SavingsContribution contribution, User updatedUser);
    Task AddSavingsWithdrawalAsync(SavingsWithdrawal withdrawal, User updatedUser);
}

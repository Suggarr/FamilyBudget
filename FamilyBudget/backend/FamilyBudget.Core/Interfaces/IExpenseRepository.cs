using FamilyBudget.Core.Enums;
using FamilyBudget.Core.Models;

namespace FamilyBudget.Core.Interfaces
{
    public interface IExpenseRepository
    {
        Task<Guid> AddAsync(Expense expense);
        Task<Guid> DeleteAsync(Guid id);
        Task<List<Expense>> GetByFamilyIdAsync(Guid familyId);
        Task<List<Expense>> GetByPeriodAsync(Guid familyId, DateTime startDate, DateTime endDate);
        Task<List<Expense>> GetByUserIdAsync(Guid userId);
        Task<Expense?> GetByIdAsync(Guid id);
        Task<(List<Expense> Items, int TotalCount)> GetPageByFamilyIdAsync(Guid familyId, int page, int pageSize,
            CancellationToken ct = default);

        Task<Expense?> GetByIdForFamilyAsync(Guid expenseId, Guid familyId, CancellationToken ct = default);
        Task<Guid> UpdateAsync(Guid id, decimal amount, string description, DateTime date, ExpenseCategory category);
    }
}

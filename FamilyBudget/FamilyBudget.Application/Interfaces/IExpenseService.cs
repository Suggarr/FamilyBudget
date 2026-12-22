using CSharpFunctionalExtensions;
using FamilyBudget.Application.Dtos.Common;
using FamilyBudget.Application.Dtos.Expenses;
using FamilyBudget.Core.Enums;

namespace FamilyBudget.Application.Interfaces
{
    public interface IExpenseService
    {
        Task<Result<Guid, ExpenseError>> AddAsync(
            Guid accountId,
            ExpenseRequest expenseRequest,
            Guid? expectedFamilyId = null,
            CancellationToken ct = default);
        Task<Result<PagedResult<ExpenseDto>, ExpenseError>> GetPageAsync(Guid accountId,
            int page, int pageSize, CancellationToken cancellationToken = default);
        Task<Result<ExpenseDto, ExpenseError>> GetByIdAsync(Guid accountId, Guid expenseId,
            CancellationToken ct = default);
        Task<UnitResult<ExpenseError>> DeleteAsync(Guid accountId, Guid expenseId, CancellationToken ct = default);
        Task<UnitResult<ExpenseError>> UpdateAsync(
            Guid accountId,
            Guid expenseId,
            ExpenseRequest expenseRequest,
            CancellationToken ct = default);
        Task<List<ExpenseDto>> GetByFamilyIdAsync(Guid familyId);
        Task<List<ExpenseDto>> GetByPeriodAsync(Guid familyId, DateTime startDate, DateTime endDate);
    }
}
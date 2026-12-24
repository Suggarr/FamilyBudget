using CSharpFunctionalExtensions;
using FamilyBudget.Application.Dtos.Common;
using FamilyBudget.Application.Dtos.Incomes;
using FamilyBudget.Core.Enums;

namespace FamilyBudget.Application.Interfaces
{
    public interface IIncomeService
    {
        Task<Result<Guid, IncomeError>> AddAsync(Guid accountId, IncomeRequest incomeRequest, CancellationToken ct = default);
        Task<UnitResult<IncomeError>> DeleteAsync(Guid accountId, Guid incomeId, CancellationToken ct = default);
        Task<List<IncomeDto>> GetByFamilyAsync(Guid familyId);
        Task<List<IncomeDto>> GetByPeriodAsync(Guid familyId, DateTime from, DateTime to);
        Task<Result<PagedResult<IncomeDto>, IncomeError>> GetPageAsync(
            Guid accountId,
            int page,
            int pageSize,
            CancellationToken ct = default);
        Task<Result<IncomeDto, IncomeError>>
            GetByIdAsync(Guid accountId, Guid incomeId, CancellationToken ct = default);
        Task<UnitResult<IncomeError>> UpdateAsync(Guid accountId, Guid incomeId, IncomeRequest incomeRequest,
            CancellationToken ct = default);
    }
}

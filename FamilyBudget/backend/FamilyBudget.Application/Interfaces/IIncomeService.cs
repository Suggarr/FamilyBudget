using CSharpFunctionalExtensions;
using FamilyBudget.Application.Dtos.Incomes;
using FamilyBudget.Core.Enums;

namespace FamilyBudget.Application.Interfaces
{
    public interface IIncomeService
    {
        Task<Result<Guid, IncomeError>> AddAsync(Guid accountId, IncomeRequest incomeRequest, CancellationToken ct = default);
        Task DeleteAsync(Guid id);
        Task<List<IncomeDto>> GetByFamilyAsync(Guid familyId);
        Task<List<IncomeDto>> GetByPeriodAsync(Guid familyId, DateTime from, DateTime to);
    }
}

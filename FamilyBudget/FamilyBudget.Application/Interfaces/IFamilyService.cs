using CSharpFunctionalExtensions;
using FamilyBudget.Application.Dtos.Families;
using FamilyBudget.Core.Enums;

namespace FamilyBudget.Application.Interfaces
{
    public interface IFamilyService
    {
        Task<Result<Guid, CreateFamilyError>> CreateAsync(
            string name,
            Guid accountId,
            CancellationToken ct = default);
        Task DeleteAsync(Guid id);
        Task<FamilyDto?> GetByAccountIdAsync(Guid accountId,
            CancellationToken ct = default);
        Task<List<FamilyMemberDto>?> GetActiveByAccountIdAsync(Guid accountId, CancellationToken ct = default);
        Task<List<FamilyDto>> GetAllAsync();
        Task<FamilyDto?> GetByIdAsync(Guid id);
    }
}
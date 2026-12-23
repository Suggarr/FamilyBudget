using CSharpFunctionalExtensions;
using FamilyBudget.Application.Dtos.Families;
using FamilyBudget.Core.Enums;

namespace FamilyBudget.Application.Interfaces
{
    public interface IFamilyInviteService
    {
        Task<string> CreateInvite(Guid familyId);
        Task<bool> IsInviteValid(string code);
        Task<JoinFamilyResult> JoinFamilyAsync(
            string code,
            long telegramId,
            string userName,
            string? telegramUsername);

        Task<UnitResult<JoinByInviteError>> JoinFamilyByAccountAsync(string code, Guid accountId,
            CancellationToken ct = default);

        Task<Result<string, CreateInviteError>> CreateInviteByAccountAsync(Guid accountId,
            CancellationToken ct = default);
    }
}

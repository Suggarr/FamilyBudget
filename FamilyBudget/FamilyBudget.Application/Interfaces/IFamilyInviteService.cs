using CSharpFunctionalExtensions;
using FamilyBudget.Core.Dtos.Family;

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

        Task<Result> JoinFamilyByAccountAsync(string code, Guid accountId,
            CancellationToken ct = default);
    }
}

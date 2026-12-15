using CSharpFunctionalExtensions;
using FamilyBudget.Application.Dtos.Users;
using FamilyBudget.Core.Enums;

namespace FamilyBudget.Application.Interfaces;

public interface IUserService
{
    Task<List<UserDto>> GetByFamilyIdAsync(Guid familyId);
    Task<UserDto?> GetByIdAsync(Guid id);
    Task<UserDto?> GetByTelegramIdAsync(long telegramId);

    Task<UnitResult<LeaveFamilyError>> LeaveFamilyAsync(Guid accountId,
        CancellationToken ct = default);
    Task SetBalanceAsync(long telegramId, decimal balance);
    Task UpdateTelegramUsernameAsync(long telegramId, string? telegramUsername);
}

using System.Globalization;
using CSharpFunctionalExtensions;
using FamilyBudget.Application.Dtos.Users;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Enums;
using FamilyBudget.Core.Interfaces;
using FamilyBudget.Core.Models;
using FamilyBudget.Core.Models.Auth;

namespace FamilyBudget.Application.Services;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IExternalLoginRepository _externalLoginRepository;

    public UserService(
        IUserRepository userRepository,
        IExternalLoginRepository externalLoginRepository)
    {
        _userRepository = userRepository;
        _externalLoginRepository = externalLoginRepository;
    }

    public async Task<UserDto?> GetByTelegramIdAsync(long telegramId)
    {
        var providerSubject = ToTelegramSubject(telegramId);
        var user = await _userRepository.GetByExternalLoginAsync(
            ExternalLoginProvider.Telegram,
            providerSubject);

        if (user is null)
        {
            return null;
        }

        var login = await _externalLoginRepository.GetAsync(
            ExternalLoginProvider.Telegram,
            providerSubject);

        return ToDto(user, login);
    }

    public async Task<UserDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var user = await _userRepository.GetByIdAsync(id, ct);
        if (user is null)
        {
            return null;
        }

        var login = await _externalLoginRepository.GetByAccountIdAsync(
            id,
            ExternalLoginProvider.Telegram,
            ct);

        return ToDto(user, login);
    }

    public async Task<List<UserDto>> GetByFamilyIdAsync(Guid familyId)
    {
        var users = await _userRepository.GetByFamilyIdAsync(familyId);
        var logins = await _externalLoginRepository.GetByAccountIdsAsync(
            users.Select(user => user.Id).ToArray(),
            ExternalLoginProvider.Telegram);
        var loginsByAccountId = logins.ToDictionary(login => login.AccountId);

        return users
            .Select(user => ToDto(
                user,
                loginsByAccountId.GetValueOrDefault(user.Id)))
            .ToList();
    }

    public async Task<UnitResult<LeaveFamilyError>> LeaveFamilyAsync(Guid accountId,
        CancellationToken ct = default)
    {
        var user = await _userRepository.GetByIdAsync(accountId, ct);
        if (user is null)
        {
            return UnitResult.Failure(LeaveFamilyError.UserNotFound);
        }
    
        var familyId = user.FamilyId;
        var result = user.LeaveFamily();

        if (result.IsFailure)
        {
            return UnitResult.Failure(LeaveFamilyError.UserNotInFamily);
        }
        
        var updated = await _userRepository.TryLeaveFamilyAsync(
            user.Id,
            familyId!.Value,
            ct);

        return updated ? 
            UnitResult.Success<LeaveFamilyError>() : 
            UnitResult.Failure(LeaveFamilyError.MembershipConflict);
    }

    public async Task<UnitResult<SetBalanceError>> SetBalanceAsync(Guid accountId, decimal balance, CancellationToken ct = default)
    {
        var user = await _userRepository.GetByIdAsync(accountId, ct);
        if (user is null)
        {
            return UnitResult.Failure(SetBalanceError.UserNotFound);
        }

        var currentBalance = user.Balance;
        var result = user.SetBalance(balance);
        if (result.IsFailure)
        {
            return UnitResult.Failure(SetBalanceError.InvalidBalance);
        }

        var updated = await _userRepository.TrySetBalanceAsync(user.Id,
            currentBalance,
            user.Balance,
            ct);

        return updated ? 
            UnitResult.Success<SetBalanceError>() : 
            UnitResult.Failure(SetBalanceError.BalanceConflict);
    }

    public async Task UpdateTelegramUsernameAsync(
        long telegramId,
        string? telegramUsername)
    {
        var user = await FindTelegramUserAsync(telegramId);
        if (user is null)
        {
            return;
        }

        var providerSubject = ToTelegramSubject(telegramId);
        var login = await _externalLoginRepository.GetAsync(
            ExternalLoginProvider.Telegram,
            providerSubject);

        if (login is null)
        {
            return;
        }

        var result = login.Touch(DateTimeOffset.UtcNow, telegramUsername);
        if (result.IsFailure)
        {
            throw new InvalidOperationException(result.Error);
        }

        await _externalLoginRepository.UpdateAsync(login);
    }

    private Task<User?> FindTelegramUserAsync(long telegramId) =>
        _userRepository.GetByExternalLoginAsync(
            ExternalLoginProvider.Telegram,
            ToTelegramSubject(telegramId));

    private static UserDto ToDto(User user, ExternalLogin? telegramLogin)
    {
        long? telegramId = null;
        if (telegramLogin is not null &&
            long.TryParse(
                telegramLogin.ProviderSubject,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var parsedTelegramId))
        {
            telegramId = parsedTelegramId;
        }

        return new UserDto(
            user.Id,
            user.FamilyId,
            user.Name,
            telegramId,
            user.Balance,
            telegramLogin?.ProviderUsername);
    }

    private static string ToTelegramSubject(long telegramId)
    {
        if (telegramId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(telegramId),
                "TelegramId must be greater than zero.");
        }

        return telegramId.ToString(CultureInfo.InvariantCulture);
    }
}

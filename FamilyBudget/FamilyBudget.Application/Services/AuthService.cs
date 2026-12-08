using FamilyBudget.Application.Dtos.Auth;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Exceptions;
using FamilyBudget.Core.Interfaces;
using FamilyBudget.Core.Models;
using FamilyBudget.Core.Models.Auth;

namespace FamilyBudget.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IAccountRepository _accountRepository;
    private readonly IAccountRegistrationWriter _accountRegistrationWriter;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenProvider _tokenProvider;
    private readonly IRefreshTokenRepository _refreshTokenRepository;

    public AuthService(IAccountRepository accountRepository, IAccountRegistrationWriter accountRegistrationWriter,
        IPasswordHasher passwordHasher, ITokenProvider tokenProvider, IRefreshTokenRepository refreshTokenRepository)
    {
        _accountRepository = accountRepository;
        _accountRegistrationWriter = accountRegistrationWriter;
        _passwordHasher = passwordHasher;
        _tokenProvider = tokenProvider;
        _refreshTokenRepository = refreshTokenRepository;
    }

    public async Task<Guid> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = LocalCredential.NormalizeEmail(request.Email);
        if (await _accountRepository.GetCredentialByNormalizedEmailAsync(
                normalizedEmail, cancellationToken) is not null)
        {
            throw new EmailAlreadyRegisteredException();
        }

        var accountId = Guid.NewGuid();
        var utcNow = DateTimeOffset.UtcNow;

        var accountResult = Account.Create(accountId, request.DisplayName, utcNow);
        if (accountResult.IsFailure)
        {
            throw new ArgumentException(accountResult.Error, nameof(request));
        }

        var userResult = User.Create(accountId, null, request.DisplayName);
        if (userResult.IsFailure)
        {
            throw new ArgumentException(userResult.Error, nameof(request));
        }

        var passwordHash = _passwordHasher.Hash(accountResult.Value, request.Password);
        var credentialResult = LocalCredential.Create(
            accountId, request.Email, passwordHash, utcNow);
        if (credentialResult.IsFailure)
        {
            throw new ArgumentException(credentialResult.Error, nameof(request));
        }

        await _accountRegistrationWriter.CreateAsync(
            accountResult.Value,
            credentialResult.Value,
            userResult.Value,
            cancellationToken);

        return accountId;
    }

    private async Task<Account?> ValidateCredential(LoginRequest loginRequest, CancellationToken cancellationToken)
    {
        var normalizedEmail = LocalCredential.NormalizeEmail(loginRequest.Email);

        var credential = await _accountRepository.GetCredentialByNormalizedEmailAsync(normalizedEmail, cancellationToken);

        if (credential is null)
        {
            return null;
        }

        var account = await _accountRepository.GetByIdAsync(credential.AccountId, cancellationToken);

        if (account is null || !account.IsActive)
        {
            return null;
        }

        return _passwordHasher.Verify(account, credential.PasswordHash, loginRequest.Password) ? account : null;
    }

    public async Task<IssuedTokens?> LoginAsync(LoginRequest loginRequest, CancellationToken ct = default)
    {
        var account = await ValidateCredential(loginRequest, ct);

        if (account is null)
        {
            return null;
        }

        var newAccessToken = _tokenProvider.GenerateAccessToken(account.Id);
        var newRefreshToken = _tokenProvider.GenerateRefreshToken();

        var refreshTokenHash = _tokenProvider.HashRefreshToken(newRefreshToken.Token);

        var refreshToken = RefreshToken.Create(Guid.NewGuid(), account.Id, refreshTokenHash, DateTimeOffset.UtcNow, newRefreshToken.ExpiresAtUtc);
        if (refreshToken.IsFailure)
        {
            throw new ArgumentException(refreshToken.Error);
        }
        
        var refreshTokenResult = refreshToken.Value;

        await _refreshTokenRepository.AddAsync(refreshTokenResult, ct);

        return new IssuedTokens(newAccessToken,newRefreshToken);
    }

    public async Task<IssuedTokens?> RefreshTokensAsync(string refreshToken, CancellationToken ct = default)
    {
        var refreshTokenHash = _tokenProvider.HashRefreshToken(refreshToken);
        
        var currentRefreshToken = await _refreshTokenRepository.GetByTokenHashAsync(refreshTokenHash, ct);
        if (currentRefreshToken is null || !currentRefreshToken.IsActive(DateTimeOffset.UtcNow))
        {
            return null;
        }
        
        var account = await _accountRepository.GetByIdAsync(currentRefreshToken.AccountId, ct);

        if (account is null || !account.IsActive)
        {
            return null;
        }

        var newAccessToken = _tokenProvider.GenerateAccessToken(account.Id);
        var newRefreshToken = _tokenProvider.GenerateRefreshToken();
        
        var newRefreshTokenHash = _tokenProvider.HashRefreshToken(newRefreshToken.Token);

        var replacementResult = RefreshToken.Create(
            Guid.NewGuid(), 
            currentRefreshToken.AccountId,
            newRefreshTokenHash,
            DateTimeOffset.UtcNow,
            newRefreshToken.ExpiresAtUtc);
        
        if (replacementResult.IsFailure)
        {
            throw new ArgumentException(replacementResult.Error);
        }
        var replacementToken = replacementResult.Value;

        var markingAsUsed = currentRefreshToken.MarkAsUsed(DateTimeOffset.UtcNow, replacementToken.Id);
        if (markingAsUsed.IsFailure)
        {
            return null;
        }
        
        var rotation = await _refreshTokenRepository.RotateRefreshTokenAsync(currentRefreshToken, replacementToken, ct);
        if (rotation is false)
        {
            return null;
        }
        
        return new IssuedTokens(newAccessToken,newRefreshToken);
    }

    public async Task LogOutAsync(string refreshToken, CancellationToken ct = default)
    {
        var refreshTokenHash = _tokenProvider.HashRefreshToken(refreshToken);
        var currentRefreshToken = await _refreshTokenRepository.GetByTokenHashAsync(refreshTokenHash, ct);
        if (currentRefreshToken is null || !currentRefreshToken.IsActive(DateTimeOffset.UtcNow))
        {
            return;
        }
        
        var revokedToken = currentRefreshToken.Revoke(DateTimeOffset.UtcNow);

        if (revokedToken.IsFailure)
        {
            return;
        }
        
        await _refreshTokenRepository.UpdateAsync(currentRefreshToken, ct);
    }
}

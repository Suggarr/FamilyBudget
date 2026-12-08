using AutoMapper;
using FamilyBudget.Core.Interfaces;
using FamilyBudget.Core.Models.Auth;
using FamilyBudget.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace FamilyBudget.Persistence.Repositories;

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly ApplicationDbContext _context;
    private readonly IMapper _mapper;

    public RefreshTokenRepository(ApplicationDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<RefreshToken?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var refreshTokenEntity = await _context.RefreshTokens
            .AsNoTracking()
            .SingleOrDefaultAsync(t => t.Id == id, cancellationToken);

        return refreshTokenEntity is null ? null : _mapper.Map<RefreshToken>(refreshTokenEntity);
    }

    public async Task<IReadOnlyList<RefreshToken>> GetByAccountIdAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        var refreshTokenEntities = await _context.RefreshTokens
            .AsNoTracking()
            .Where(t => t.AccountId == accountId)
            .OrderByDescending(t => t.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IReadOnlyList<RefreshToken>>(refreshTokenEntities);
    }

    public async Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        var refreshTokenEntity = await _context.RefreshTokens
            .AsNoTracking()
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

        return refreshTokenEntity is null ? null : _mapper.Map<RefreshToken>(refreshTokenEntity);
    }

    public async Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default)
    {
        var refreshTokenEntity = _mapper.Map<RefreshTokenEntity>(refreshToken);

        await _context.RefreshTokens.AddAsync(refreshTokenEntity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> RotateRefreshTokenAsync(RefreshToken currentToken, RefreshToken replacementToken, CancellationToken cancellationToken = default)
    {
        if (currentToken.AccountId != replacementToken.AccountId)
        {
            throw new InvalidOperationException("Both refresh tokens must belong to the one account.");
        }

        if (!currentToken.UsedAtUtc.HasValue || currentToken.ReplacedByTokenId != replacementToken.Id)
        {
            throw new InvalidOperationException("Current refresh token must be marked as used by the replacement token.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var account = await _context.Accounts
                .FromSqlInterpolated($"SELECT * FROM \"Accounts\" WHERE \"Id\" = {currentToken.AccountId} FOR UPDATE")
                .SingleOrDefaultAsync(cancellationToken);
                // ?? throw new InvalidOperationException("Account was not found.");

            if (account is null || account.DisabledAtUtc.HasValue)
            {
                // throw new InvalidOperationException("Account is disabled.");
                return false;
            }

            var storedToken = await _context.RefreshTokens
                .FromSqlInterpolated($"SELECT * FROM \"RefreshTokens\" WHERE \"Id\" = {currentToken.Id} FOR UPDATE")
                .SingleOrDefaultAsync(cancellationToken);
                // ?? throw new InvalidOperationException("Refresh token was not found.");

            if (storedToken is null || storedToken.AccountId != currentToken.AccountId 
                || storedToken.UsedAtUtc.HasValue || storedToken.RevokedAtUtc.HasValue)
            {
                // throw new InvalidOperationException("Refresh token is no longer active.");
                return false;
            }

            if (storedToken.ExpiresAtUtc <= currentToken.UsedAtUtc.Value)
            {
                // throw new InvalidOperationException("Refresh token has expired.");
                return false;
            }

            var replacementEntity = _mapper.Map<RefreshTokenEntity>(replacementToken);
            await _context.RefreshTokens.AddAsync(replacementEntity, cancellationToken);

            storedToken.UsedAtUtc = currentToken.UsedAtUtc;
            storedToken.ReplacedByTokenId = replacementToken.Id;
            storedToken.ReplacedByToken = replacementEntity;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return true;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            _context.ChangeTracker.Clear();
            throw;
        }
    }

    public Task UpdateAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default) =>
        _context.RefreshTokens
            .Where(e => e.Id == refreshToken.Id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.RevokedAtUtc, refreshToken.RevokedAtUtc),
                cancellationToken);


}

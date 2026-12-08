using FamilyBudget.Core.Models.Auth;

namespace FamilyBudget.Core.Interfaces
{
    public interface IRefreshTokenRepository
    {
        Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<RefreshToken>> GetByAccountIdAsync(Guid accountId, CancellationToken cancellationToken = default);
        Task<RefreshToken?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
        Task<bool> RotateRefreshTokenAsync(RefreshToken currentToken, RefreshToken replacementToken, CancellationToken cancellationToken = default);
        Task UpdateAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default);
    }
}
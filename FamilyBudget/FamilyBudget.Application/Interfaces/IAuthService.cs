using FamilyBudget.Application.Dtos.Auth;
using FamilyBudget.Core.Models.Auth;

namespace FamilyBudget.Application.Interfaces;

public interface IAuthService
{
    Task<Guid> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<IssuedTokens?> LoginAsync(LoginRequest loginRequest, CancellationToken ct = default);
    Task<IssuedTokens?> RefreshTokensAsync(string refreshToken, CancellationToken ct = default);
    Task LogOutAsync(string refreshToken, CancellationToken ct = default);
}

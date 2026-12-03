using FamilyBudget.Application.Dtos.Auth;
namespace FamilyBudget.Application.Interfaces;

public interface IAuthService
{
    Task<Guid> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<TokenResponse?> LoginAsync(LoginRequest loginRequest, CancellationToken ct = default);
    Task<TokenResponse?> RefreshTokensAsync(string refreshToken, CancellationToken ct = default);
    Task LogOutAsync(string refreshToken, CancellationToken ct = default);
}

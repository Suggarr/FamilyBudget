using FamilyBudget.Core.Models.Auth;

namespace FamilyBudget.Application.Dtos.Auth
{
    public record IssuedTokens(TokenResult AccessToken, TokenResult RefreshToken);
}
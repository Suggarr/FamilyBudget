namespace FamilyBudget.Application.Dtos.Auth
{
    public record TokenResponse(string AccessToken, string RefreshToken);
}
using System.Security.Claims;

namespace FamilyBudget.API.Authentication;

public static class ClaimsPrincipalExtensions
{
    public static bool TryGetAccountId(this ClaimsPrincipal? principal, out Guid accountId)
    {
        var claimValue = principal?.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(claimValue, out accountId) && accountId != Guid.Empty;
    }
}
using FamilyBudget.Core.Models.Auth;

namespace FamilyBudget.API.Authentication;

public class CookieService
{
    internal const string AccessTokenCookieName = "AccessToken";
    internal const string RefreshTokenCookieName = "RefreshToken";

    public void WriteCookies(HttpResponse response, TokenResult accessToken, TokenResult refreshToken)
    {
        response.Cookies.Append(AccessTokenCookieName, accessToken.Token, 
            CreateOptions("/", accessToken.ExpiresAtUtc));
        response.Cookies.Append(RefreshTokenCookieName, refreshToken.Token, 
            CreateOptions("/api/auth", refreshToken.ExpiresAtUtc));
    }

    public void DeleteCookies(HttpResponse response)
    {
        response.Cookies.Delete(AccessTokenCookieName, CreateOptions("/"));
        response.Cookies.Delete(RefreshTokenCookieName, CreateOptions("/api/auth"));
    }

    private CookieOptions CreateOptions(string path, DateTimeOffset? expires = null) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Lax,
        Path = path,
        Expires = expires
    };
}
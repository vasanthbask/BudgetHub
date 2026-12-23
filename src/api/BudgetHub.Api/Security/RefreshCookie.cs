using BudgetHub.Application.Auth;

namespace BudgetHub.Api.Security;

public static class RefreshCookie
{
    private const string Name = "budgethub_refresh";

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    public static void Write(HttpResponse response, AuthTokens tokens) =>
        response.Cookies.Append(Name, tokens.RefreshToken, CreateOptions(tokens.RefreshTokenExpires));

    public static void Delete(HttpResponse response) =>
        response.Cookies.Delete(Name, CreateOptions(null));

    private static CookieOptions CreateOptions(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/api/v1/auth",
        Expires = expires
    };
}
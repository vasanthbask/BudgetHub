using BudgetHub.Application.Auth;

namespace BudgetHub.Api.Security;

public static class RefreshCookie
{
    private const string Name = "budgethub_refresh";

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    public static void Write(HttpResponse response, AuthTokens tokens) =>
        response.Cookies.Append(Name, tokens.RefreshToken, CreateOptions(response, tokens.RefreshTokenExpires));

    public static void Delete(HttpResponse response) =>
        response.Cookies.Delete(Name, CreateOptions(response, null));

    private static CookieOptions CreateOptions(HttpResponse response, DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = MustBeSecure(response.HttpContext),
        SameSite = SameSiteMode.Strict,
        Path = "/api/v1/auth",
        Expires = expires
    };

    // Safari drops secure cookies on http://localhost, so plain HTTP is allowed in development only.
    private static bool MustBeSecure(HttpContext context) =>
        context.Request.IsHttps
        || !context.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment();
}
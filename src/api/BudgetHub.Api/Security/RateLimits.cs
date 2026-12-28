using System.Threading.RateLimiting;

namespace BudgetHub.Api.Security;

public static class RateLimits
{
    public const string Credentials = "credentials";
    public const string Session = "session";
    public const string BudgetReads = "budget-reads";
    public const string BudgetWrites = "budget-writes";

    public static IServiceCollection AddRateLimits(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(Credentials, context => PerMinute(GetIpAddress(context), 10));
            options.AddPolicy(Session, context => PerMinute(GetIpAddress(context), 60));
            options.AddPolicy(BudgetReads, context => PerMinute(GetUser(context), 120));
            options.AddPolicy(BudgetWrites, context => PerMinute(GetUser(context), 30));
        });

    private static RateLimitPartition<string> PerMinute(string key, int permits) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = TimeSpan.FromMinutes(1)
        });

    private static string GetUser(HttpContext context) =>
        context.User.FindFirst("sub")?.Value ?? GetIpAddress(context);

    private static string GetIpAddress(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
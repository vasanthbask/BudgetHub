using System.Threading.RateLimiting;

namespace BudgetHub.Api.Security;

public static class RateLimits
{
    public const string Credentials = "credentials";
    public const string Session = "session";

    public static IServiceCollection AddRateLimits(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(Credentials, context => PerIpAddress(context, permitsPerMinute: 10));
            options.AddPolicy(Session, context => PerIpAddress(context, permitsPerMinute: 60));
        });

    private static RateLimitPartition<string> PerIpAddress(HttpContext context, int permitsPerMinute) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitsPerMinute,
                Window = TimeSpan.FromMinutes(1)
            });
}
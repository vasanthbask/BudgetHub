namespace BudgetHub.Api.Security;

// Protects the endpoints that rely on the refresh cookie from other websites.
public sealed class SameOriginFilter(IConfiguration configuration) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.HttpContext.Request;
        var origin = request.Headers.Origin.ToString();

        if (origin.Length > 0
            && !IsSame(origin, configuration["App:PublicUrl"])
            && !IsSame(origin, $"{request.Scheme}://{request.Host}"))
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Origin not allowed.");
        }

        return await next(context);
    }

    private static bool IsSame(string origin, string? allowed) =>
        string.Equals(origin, allowed?.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
}
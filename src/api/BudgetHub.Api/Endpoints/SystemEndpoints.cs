namespace BudgetHub.Api.Endpoints;

public sealed record SystemInfoResponse(string Name, string Status, DateTimeOffset ServerTimeUtc);

public static class SystemEndpoints
{
    public static IEndpointRouteBuilder MapSystemEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/system").WithTags("System");

        group.MapGet("/info", () =>
                TypedResults.Ok(new SystemInfoResponse("BudgetHub API", "Running", DateTimeOffset.UtcNow)))
            .WithName("GetSystemInfo")
            .WithSummary("Returns basic API status.");

        return app;
    }
}
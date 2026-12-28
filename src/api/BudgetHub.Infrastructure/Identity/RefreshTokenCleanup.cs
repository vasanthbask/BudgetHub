using BudgetHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BudgetHub.Infrastructure.Identity;

// Deletes the tokens of sessions that are over. Several pods can run this safely at the same time.
internal sealed class RefreshTokenCleanup(
    IServiceScopeFactory scopes, TimeProvider clock, ILogger<RefreshTokenCleanup> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Waits first, so that starting the API never depends on this.
        await Task.Delay(TimeSpan.FromMinutes(5), clock, stoppingToken);
        using var timer = new PeriodicTimer(TimeSpan.FromDays(1), clock);

        do
        {
            await DeleteAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task DeleteAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var now = clock.GetUtcNow();

            // Used tokens stay until their session is over, because they are what reveals a stolen token.
            var count = await db.RefreshTokens.Where(t => t.SessionExpiresDate < now).ExecuteDeleteAsync(ct);
            logger.LogInformation("Deleted {Count} expired refresh tokens.", count);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Expired refresh tokens could not be deleted. The next attempt is tomorrow.");
        }
    }
}
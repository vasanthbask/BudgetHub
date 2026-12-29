using BudgetHub.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BudgetHub.Infrastructure.Persistence;

// Runs as a short job before each release, with an identity that may change tables. The API itself may not.
public static class DatabaseMigrator
{
    public static async Task RunAsync(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddLogging(logging => logging
            .AddSimpleConsole(console => console.SingleLine = true)
            .SetMinimumLevel(LogLevel.Warning)
            .AddFilter("Microsoft.EntityFrameworkCore.Migrations", LogLevel.Information));

        // The same registrations as the API, so both see the same tables.
        services.AddInfrastructure(connectionString);
        services.AddAuth(keyVault: null);

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Creating an index on a large table can take a while.
        db.Database.SetCommandTimeout(TimeSpan.FromMinutes(5));

        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        Console.WriteLine(pending.Count == 0
            ? "The database is up to date."
            : $"Applying {pending.Count} migration(s): {string.Join(", ", pending)}");

        // Also runs when nothing is pending, because it then checks that no migration was forgotten.
        await db.Database.MigrateAsync();
        Console.WriteLine("Done.");
    }
}
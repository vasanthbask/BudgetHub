using BudgetHub.Application.Budgets;
using BudgetHub.Infrastructure.Budgets;
using BudgetHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BudgetHub.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

        services.AddScoped<IBudgetStore, BudgetStore>();
        services.AddScoped<IBudgetQueries, BudgetQueries>();
        services.AddScoped<BudgetCommands>();

        return services;
    }
}
using Azure.Communication.Email;
using BudgetHub.Application.Auth;
using BudgetHub.Infrastructure.Credentials;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BudgetHub.Infrastructure.Email;

public static class EmailRegistration
{
    public static IServiceCollection AddEmail(
        this IServiceCollection services, IConfiguration configuration, bool isDevelopment)
    {
        var endpoint = configuration["Email:Endpoint"];
        var sender = configuration["Email:Sender"];

        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(sender))
        {
            if (!isDevelopment)
            {
                throw new InvalidOperationException("Email:Endpoint and Email:Sender are required.");
            }

            return services.AddSingleton<IEmailSender, LogEmailSender>();
        }

        var settings = new EmailSettings(new Uri(endpoint), sender);

        return services
            .AddSingleton(settings)
            .AddSingleton(new EmailClient(settings.Endpoint, AzureCredentials.Create(isDevelopment)))
            .AddSingleton<EmailQueue>()
            .AddSingleton<IEmailSender, QueuedEmailSender>()
            .AddHostedService<EmailWorker>();
    }
}
using BudgetHub.Application.Auth;
using Microsoft.Extensions.Logging;

namespace BudgetHub.Infrastructure.Email;

// Development only. It writes emails, including their secret links, to the log.
internal sealed class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body, CancellationToken ct)
    {
        logger.LogInformation("EMAIL to {To}\nSubject: {Subject}\n{Body}", to, subject, body);
        return Task.CompletedTask;
    }
}
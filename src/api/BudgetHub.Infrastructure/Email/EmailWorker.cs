using Azure;
using Azure.Communication.Email;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BudgetHub.Infrastructure.Email;

internal sealed record EmailSettings(Uri Endpoint, string Sender);

internal sealed class EmailWorker(
    EmailQueue queue, EmailClient client, EmailSettings settings, ILogger<EmailWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Reads until the queue is completed, so a normal shutdown still sends what is waiting.
        await foreach (var email in queue.Reader.ReadAllAsync(CancellationToken.None))
        {
            await SendAsync(email);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        queue.Complete();

        if (ExecuteTask is { } running)
        {
            await Task.WhenAny(running, Task.Delay(Timeout.Infinite, cancellationToken));
        }

        await base.StopAsync(cancellationToken);
    }

    private async Task SendAsync(QueuedEmail email)
    {
        // The client retries temporary failures itself within this time.
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));

        try
        {
            var content = new EmailContent(email.Subject) { PlainText = email.Body };
            var message = new EmailMessage(settings.Sender, email.To, content);
            var operation = await client.SendAsync(WaitUntil.Started, message, timeout.Token);
            logger.LogInformation("Email {OperationId} was accepted for delivery.", operation.Id);
        }
        catch (Exception exception)
        {
            // Never log the address or body: the body holds a secret link.
            logger.LogError(exception, "An email could not be sent.");
        }
    }
}
using System.Threading.Channels;
using BudgetHub.Application.Auth;

namespace BudgetHub.Infrastructure.Email;

internal sealed record QueuedEmail(string To, string Subject, string Body);

internal sealed class EmailQueue
{
    private readonly Channel<QueuedEmail> _channel = Channel.CreateBounded<QueuedEmail>(1000);

    public ChannelReader<QueuedEmail> Reader => _channel.Reader;

    public ValueTask AddAsync(QueuedEmail email, CancellationToken ct) => _channel.Writer.WriteAsync(email, ct);

    public void Complete() => _channel.Writer.TryComplete();
}

// Returns at once, so response times never reveal whether an account exists.
internal sealed class QueuedEmailSender(EmailQueue queue) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body, CancellationToken ct) =>
        queue.AddAsync(new QueuedEmail(to, subject, body), ct).AsTask();
}
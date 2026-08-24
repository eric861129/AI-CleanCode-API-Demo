using Microsoft.Extensions.Options;
using WorkItems.Api.Models;
using WorkItems.Api.UseCases.NotificationDelivery;

namespace WorkItems.Api.NotificationProviders.Queued;

/// <summary>
/// 提供佇列情境使用的決定性通知 Gateway，不進行真實網路呼叫。
/// </summary>
public sealed class QueuedNotificationGateway(IOptions<QueuedNotificationOptions> options)
    : IWorkItemNotificationSender
{
    private readonly QueuedNotificationOptions notificationOptions = options.Value;

    /// <inheritdoc />
    public Task<bool> SendOverdueAsync(
        WorkItem workItem,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var succeeded = !workItem.Title.Contains(
            notificationOptions.FailureTitleMarker,
            StringComparison.OrdinalIgnoreCase);
        return Task.FromResult(succeeded);
    }

    /// <inheritdoc />
    public Task<bool> SendEscalationAsync(
        WorkItem workItem,
        string idempotencyKey,
        CancellationToken cancellationToken) =>
        SendOverdueAsync(workItem, idempotencyKey, cancellationToken);
}

using Microsoft.Extensions.Options;
using WorkItems.Api.Models;

namespace WorkItems.Api.Notifications;

/// <summary>
/// 提供 Queue 情境使用、但不連接外部佇列的決定性通知 Gateway。
/// </summary>
public sealed class QueuedNotificationGateway(IOptions<DemoNotificationOptions> options)
    : INotificationGateway
{
    private readonly DemoNotificationOptions notificationOptions = options.Value;

    /// <inheritdoc />
    public Task<bool> SendOverdueAsync(
        WorkItem workItem,
        CancellationToken cancellationToken) =>
        DeterministicNotificationResult.FromTitle(
            workItem.Title,
            notificationOptions.FailureTitleMarker,
            cancellationToken);

    /// <inheritdoc />
    public Task<bool> SendEscalationAsync(
        WorkItem workItem,
        CancellationToken cancellationToken) =>
        DeterministicNotificationResult.FromTitle(
            workItem.Title,
            notificationOptions.FailureTitleMarker,
            cancellationToken);
}

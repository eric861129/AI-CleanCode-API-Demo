using Microsoft.Extensions.Options;
using WorkItems.Api.Models;

namespace WorkItems.Api.Notifications;

/// <summary>
/// 提供模擬佇列通知的決定性 Gateway。
/// </summary>
public sealed class QueuedNotificationGateway(IOptions<NotificationBehaviorOptions> options)
    : INotificationGateway
{
    private readonly NotificationBehaviorOptions notificationOptions = options.Value;

    /// <inheritdoc />
    public Task<bool> SendOverdueAsync(WorkItem workItem, CancellationToken cancellationToken)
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
        CancellationToken cancellationToken) =>
        SendOverdueAsync(workItem, cancellationToken);
}

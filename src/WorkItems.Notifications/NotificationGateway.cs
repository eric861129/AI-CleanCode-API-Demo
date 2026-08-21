using WorkItems.Api.Models;

namespace WorkItems.Api.Notifications;

/// <summary>
/// 提供本機範例使用的決定性通知 Gateway。
/// </summary>
public sealed class DemoNotificationGateway(string failureTitleMarker)
    : IWorkItemNotificationSender
{
    /// <inheritdoc />
    public Task<bool> SendOverdueAsync(WorkItem workItem, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var succeeded = !workItem.Title.Contains(
            failureTitleMarker,
            StringComparison.OrdinalIgnoreCase);
        return Task.FromResult(succeeded);
    }

    /// <inheritdoc />
    public Task<bool> SendEscalationAsync(
        WorkItem workItem,
        CancellationToken cancellationToken) =>
        SendOverdueAsync(workItem, cancellationToken);
}

/// <summary>
/// 提供佇列情境使用的決定性通知 Gateway，不進行真實網路呼叫。
/// </summary>
public sealed class QueuedNotificationGateway(string failureTitleMarker)
    : IWorkItemNotificationSender
{
    /// <inheritdoc />
    public Task<bool> SendOverdueAsync(WorkItem workItem, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var succeeded = !workItem.Title.Contains(
            failureTitleMarker,
            StringComparison.OrdinalIgnoreCase);
        return Task.FromResult(succeeded);
    }

    /// <inheritdoc />
    public Task<bool> SendEscalationAsync(
        WorkItem workItem,
        CancellationToken cancellationToken) =>
        SendOverdueAsync(workItem, cancellationToken);
}

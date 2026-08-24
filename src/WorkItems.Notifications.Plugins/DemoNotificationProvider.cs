using WorkItems.Notifications.Contracts;

namespace WorkItems.Notifications.Plugins;

/// <summary>
/// 提供本機範例使用的決定性通知供應端。
/// </summary>
/// <param name="failureTitleMarker">使通知回報失敗的標題文字。</param>
public sealed class DemoNotificationProvider(string failureTitleMarker)
    : INotificationDeliveryProvider
{
    /// <inheritdoc />
    public Task<bool> DeliverAsync(
        NotificationDeliveryRequest delivery,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var acknowledged = !delivery.Title.Contains(
            failureTitleMarker,
            StringComparison.OrdinalIgnoreCase);
        return Task.FromResult(acknowledged);
    }
}

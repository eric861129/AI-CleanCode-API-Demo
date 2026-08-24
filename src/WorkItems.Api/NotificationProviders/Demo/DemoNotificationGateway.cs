using Microsoft.Extensions.Options;
using WorkItems.Api.Models;
using WorkItems.Api.UseCases.NotificationDelivery;

namespace WorkItems.Api.NotificationProviders.Demo;

/// <summary>
/// 提供本機範例使用的決定性通知 Gateway。
/// </summary>
public sealed class DemoNotificationGateway(IOptions<DemoNotificationOptions> options)
    : IWorkItemNotificationSender
{
    private readonly DemoNotificationOptions notificationOptions = options.Value;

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

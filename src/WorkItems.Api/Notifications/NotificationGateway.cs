using Microsoft.Extensions.Options;
using WorkItems.Api.Models;
using WorkItems.Api.Ports;

namespace WorkItems.Api.Notifications;

/// <summary>
/// 通知供應端選擇設定。
/// </summary>
public sealed class NotificationProviderOptions
{
    /// <summary>
    /// 取得設定區段名稱。
    /// </summary>
    public const string SectionName = "Notification";

    /// <summary>
    /// 取得 Demo 供應端名稱。
    /// </summary>
    public const string DemoProvider = "Demo";

    /// <summary>
    /// 取得 Queued 供應端名稱。
    /// </summary>
    public const string QueuedProvider = "Queued";

    /// <summary>
    /// 取得要使用的通知供應端；未設定時使用 Demo。
    /// </summary>
    public string Provider { get; init; } = DemoProvider;
}

/// <summary>
/// Demo 通知供應商的設定。
/// </summary>
public sealed class DemoNotificationOptions
{
    /// <summary>
    /// 取得設定區段名稱。
    /// </summary>
    public const string SectionName = "DemoNotification";

    /// <summary>
    /// 取得會讓 Demo 通知回報失敗的標題文字。
    /// </summary>
    public string FailureTitleMarker { get; init; } = "[notify-fail]";
}

/// <summary>
/// 提供本機範例使用的決定性通知 Gateway。
/// </summary>
public sealed class DemoNotificationGateway(IOptions<DemoNotificationOptions> options)
    : IOverdueNotificationPort
{
    private readonly DemoNotificationOptions notificationOptions = options.Value;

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

/// <summary>
/// 提供佇列情境使用的決定性通知 Gateway，不執行真實網路或佇列呼叫。
/// </summary>
public sealed class QueuedNotificationGateway : IOverdueNotificationPort
{
    private const string FailureTitleMarker = "[notify-fail]";

    /// <inheritdoc />
    public Task<bool> SendOverdueAsync(WorkItem workItem, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var succeeded = !workItem.Title.Contains(
            FailureTitleMarker,
            StringComparison.OrdinalIgnoreCase);
        return Task.FromResult(succeeded);
    }

    /// <inheritdoc />
    public Task<bool> SendEscalationAsync(
        WorkItem workItem,
        CancellationToken cancellationToken) =>
        SendOverdueAsync(workItem, cancellationToken);
}

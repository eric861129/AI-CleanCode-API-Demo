using Microsoft.Extensions.Options;
using WorkItems.Api.Models;

namespace WorkItems.Api.Notifications;

/// <summary>
/// Demo 通知供應商的設定。
/// </summary>
public sealed class DemoNotificationOptions
{
    /// <summary>
    /// 取得預設的通知失敗標記。
    /// </summary>
    public const string DefaultFailureTitleMarker = "[notify-fail]";

    /// <summary>
    /// 取得設定區段名稱。
    /// </summary>
    public const string SectionName = "DemoNotification";

    /// <summary>
    /// 取得會讓 Demo 通知回報失敗的標題文字。
    /// </summary>
    public string FailureTitleMarker { get; init; } = DefaultFailureTitleMarker;
}

/// <summary>
/// 通知 Provider 的選擇設定。
/// </summary>
public sealed class NotificationProviderOptions
{
    /// <summary>
    /// 取得設定區段名稱。
    /// </summary>
    public const string SectionName = "Notification";

    /// <summary>
    /// 取得要使用的通知 Provider 名稱。
    /// </summary>
    public string Provider { get; init; } = "Demo";
}

/// <summary>
/// 定義逾期通知的傳送入口。
/// </summary>
public interface INotificationGateway
{
    /// <summary>
    /// 傳送工作項目逾期通知。
    /// </summary>
    /// <param name="workItem">要通知的工作項目。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>通知成功時為 <see langword="true"/>；失敗時為 <see langword="false"/>。</returns>
    Task<bool> SendOverdueAsync(WorkItem workItem, CancellationToken cancellationToken);

    /// <summary>
    /// 傳送高優先序工作項目的逾期升級通知。
    /// </summary>
    /// <param name="workItem">要通知的工作項目。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>通知成功時為 <see langword="true"/>；失敗時為 <see langword="false"/>。</returns>
    Task<bool> SendEscalationAsync(WorkItem workItem, CancellationToken cancellationToken);
}
/// <summary>
/// 提供本機範例使用的決定性通知 Gateway。
/// </summary>
public sealed class DemoNotificationGateway(IOptions<DemoNotificationOptions> options)
    : INotificationGateway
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
/// 提供 Queue 情境使用的決定性通知 Gateway，不連接外部 Queue。
/// </summary>
public sealed class QueuedNotificationGateway : INotificationGateway
{
    /// <inheritdoc />
    public Task<bool> SendOverdueAsync(
        WorkItem workItem,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var succeeded = !workItem.Title.Contains(
            DemoNotificationOptions.DefaultFailureTitleMarker,
            StringComparison.OrdinalIgnoreCase);
        return Task.FromResult(succeeded);
    }

    /// <inheritdoc />
    public Task<bool> SendEscalationAsync(
        WorkItem workItem,
        CancellationToken cancellationToken) =>
        SendOverdueAsync(workItem, cancellationToken);
}

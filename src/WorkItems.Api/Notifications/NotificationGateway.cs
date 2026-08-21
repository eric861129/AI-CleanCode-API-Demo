using Microsoft.Extensions.Options;
using WorkItems.Api.Models;

namespace WorkItems.Api.Notifications;

/// <summary>
/// 通知供應商的共同設定。
/// </summary>
public sealed class NotificationOptions
{
    /// <summary>
    /// 取得設定區段名稱。
    /// </summary>
    public const string SectionName = "Notification";

    /// <summary>
    /// 取得要使用的通知供應商名稱。
    /// </summary>
    public string Provider { get; init; } = "Demo";

    /// <summary>
    /// 取得會讓通知回報失敗的標題文字。
    /// </summary>
    public string FailureTitleMarker { get; init; } = "[notify-fail]";
}

/// <summary>
/// 定義一般逾期通知的傳送入口。
/// </summary>
public interface IOverdueNotificationGateway
{
    /// <summary>
    /// 傳送工作項目逾期通知。
    /// </summary>
    /// <param name="workItem">要通知的工作項目。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>通知成功時為 <see langword="true"/>；失敗時為 <see langword="false"/>。</returns>
    Task<bool> SendOverdueAsync(WorkItem workItem, CancellationToken cancellationToken);
}

/// <summary>
/// 定義升級通知的傳送入口。
/// </summary>
public interface IEscalationNotificationGateway
{
    /// <summary>
    /// 傳送工作項目的逾期升級通知。
    /// </summary>
    /// <param name="workItem">要通知的工作項目。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>通知成功時為 <see langword="true"/>；失敗時為 <see langword="false"/>。</returns>
    Task<bool> SendEscalationAsync(WorkItem workItem, CancellationToken cancellationToken);
}

/// <summary>
/// 定義同時具備一般逾期通知與升級通知能力的完整供應商。
/// </summary>
public interface INotificationGateway
    : IOverdueNotificationGateway, IEscalationNotificationGateway;

/// <summary>
/// 提供本機範例使用的決定性通知 Gateway。
/// </summary>
public sealed class DemoNotificationGateway(IOptions<NotificationOptions> options)
    : INotificationGateway
{
    private readonly NotificationOptions notificationOptions = options.Value;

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
/// 提供佇列情境使用的決定性通知 Gateway，不進行真實排程或網路呼叫。
/// </summary>
public sealed class QueuedNotificationGateway(IOptions<NotificationOptions> options)
    : INotificationGateway
{
    private readonly NotificationOptions notificationOptions = options.Value;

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

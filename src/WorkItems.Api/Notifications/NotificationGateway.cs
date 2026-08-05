using WorkItems.Api.Models;

namespace WorkItems.Api.Notifications;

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
}
/// <summary>
/// 提供本機範例使用的決定性通知 Gateway。
/// </summary>
public sealed class DemoNotificationGateway : INotificationGateway
{
    /// <inheritdoc />
    public Task<bool> SendOverdueAsync(WorkItem workItem, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var succeeded = !workItem.Title.Contains("[notify-fail]", StringComparison.OrdinalIgnoreCase);
        return Task.FromResult(succeeded);
    }
}

namespace WorkItems.NotificationContracts;

/// <summary>
/// 表示通知 Provider 傳送工作項目通知所需的資料。
/// </summary>
/// <param name="Title">工作項目標題。</param>
/// <param name="IdempotencyKey">通知重試時沿用的穩定冪等鍵。</param>
public sealed record WorkItemNotification(
    string Title,
    string IdempotencyKey);

/// <summary>
/// 定義工作項目通知 Provider 必須提供的傳送能力。
/// </summary>
public interface IWorkItemNotificationSender
{
    /// <summary>
    /// 傳送工作項目的一般逾期通知。
    /// </summary>
    /// <param name="notification">Provider 傳送通知所需的資料。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>通知成功時為 <see langword="true"/>；失敗時為 <see langword="false"/>。</returns>
    Task<bool> SendOverdueAsync(
        WorkItemNotification notification,
        CancellationToken cancellationToken);

    /// <summary>
    /// 傳送工作項目的逾期升級通知。
    /// </summary>
    /// <param name="notification">Provider 傳送通知所需的資料。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>通知成功時為 <see langword="true"/>；失敗時為 <see langword="false"/>。</returns>
    Task<bool> SendEscalationAsync(
        WorkItemNotification notification,
        CancellationToken cancellationToken);
}

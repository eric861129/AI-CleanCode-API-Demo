namespace WorkItems.Api.UseCases.NotificationDelivery;

/// <summary>
/// 定義通知 Outbox 的待傳送訊息處理入口。
/// </summary>
public interface INotificationOutboxDispatcher
{
    /// <summary>
    /// 嘗試取得並傳送目前可處理的待傳送訊息。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>本次實際通知嘗試摘要。</returns>
    Task<NotificationDispatchSummary> DispatchPendingAsync(
        CancellationToken cancellationToken);
}

/// <summary>
/// 表示一次 Outbox 傳送執行的通知統計。
/// </summary>
/// <param name="NotificationAttemptCount">實際呼叫通知 Gateway 的次數。</param>
/// <param name="NotificationFailureCount">沒有取得成功 ACK 的次數。</param>
/// <param name="FailedNotificationWorkItemIds">依失敗嘗試順序排列的工作項目識別碼。</param>
public sealed record NotificationDispatchSummary(
    int NotificationAttemptCount,
    int NotificationFailureCount,
    Guid[] FailedNotificationWorkItemIds);

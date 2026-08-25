namespace WorkItems.Api.UseCases.NotificationDelivery;

/// <summary>
/// 表示人工要求重新排定逾期通知的結果。
/// </summary>
public enum OverdueNotificationRetryScheduleResult
{
    /// <summary>
    /// 已將既有待傳送通知重新排定為可立即處理。
    /// </summary>
    Accepted,

    /// <summary>
    /// 找不到指定的工作項目。
    /// </summary>
    WorkItemNotFound,

    /// <summary>
    /// 工作項目尚未進入逾期狀態。
    /// </summary>
    WorkItemNotOverdue,

    /// <summary>
    /// 找不到目前可重新排定的待傳送通知。
    /// </summary>
    NoPendingNotification
}

/// <summary>
/// 定義人工重新排定逾期通知需要的應用程式能力。
/// </summary>
public interface IOverdueNotificationRetryScheduler
{
    /// <summary>
    /// 將指定工作項目的既有待傳送通知重新排定為可立即處理。
    /// </summary>
    /// <param name="workItemId">工作項目識別碼。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>重新排定結果。</returns>
    Task<OverdueNotificationRetryScheduleResult> ScheduleAsync(
        Guid workItemId,
        CancellationToken cancellationToken);
}

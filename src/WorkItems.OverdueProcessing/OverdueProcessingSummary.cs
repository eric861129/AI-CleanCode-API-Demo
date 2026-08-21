namespace WorkItems.OverdueProcessing;

/// <summary>
/// 表示一次逾期處理的狀態轉換與通知嘗試摘要。
/// </summary>
/// <param name="ProcessedCount">本次實際轉換狀態的工作項目數。</param>
/// <param name="NotificationAttemptCount">本次呼叫通知 Gateway 的次數。</param>
/// <param name="NotificationFailureCount">本次通知失敗的次數。</param>
/// <param name="FailedNotificationWorkItemIds">依通知嘗試順序排列的失敗工作項目識別碼。</param>
public sealed record OverdueProcessingSummary(
    int ProcessedCount,
    int NotificationAttemptCount,
    int NotificationFailureCount,
    Guid[] FailedNotificationWorkItemIds);

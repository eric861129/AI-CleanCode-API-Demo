namespace WorkItems.Api;

/// <summary>
/// 保存單筆到期未完成工作項目的處理結果，供批次摘要彙整使用。
/// </summary>
/// <param name="WorkItemId">工作項目識別碼。</param>
/// <param name="OverdueStatusChanged">本次是否將狀態改為逾期。</param>
/// <param name="NotificationSucceeded">本次通知是否成功。</param>
internal sealed record DueIncompleteWorkItemProcessingResult(
    Guid WorkItemId,
    bool OverdueStatusChanged,
    bool NotificationSucceeded);

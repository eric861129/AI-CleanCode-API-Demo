namespace WorkItems.WorkItemLifecycle;

/// <summary>
/// 表示工作項目狀態轉換後要原子建立的通知意圖。
/// </summary>
/// <param name="WorkItemId">關聯的工作項目識別碼。</param>
/// <param name="NotificationKind">通知種類。</param>
/// <param name="IdempotencyKey">通知供應商重試時沿用的穩定冪等鍵。</param>
/// <param name="CreatedAtUtc">通知意圖的 UTC 建立時間。</param>
public sealed record NotificationIntent(
    Guid WorkItemId,
    string NotificationKind,
    string IdempotencyKey,
    DateTimeOffset CreatedAtUtc)
{
    /// <summary>
    /// 建立工作項目進入 Overdue 狀態後的通知意圖。
    /// </summary>
    /// <param name="workItemId">關聯的工作項目識別碼。</param>
    /// <param name="notificationKind">通知種類。</param>
    /// <param name="createdAtUtc">通知意圖的 UTC 建立時間。</param>
    /// <returns>包含穩定冪等鍵的通知意圖。</returns>
    public static NotificationIntent Create(
        Guid workItemId,
        string notificationKind,
        DateTimeOffset createdAtUtc) =>
        new(
            workItemId,
            notificationKind,
            $"work-item:{workItemId}:status:Overdue",
            createdAtUtc);
}

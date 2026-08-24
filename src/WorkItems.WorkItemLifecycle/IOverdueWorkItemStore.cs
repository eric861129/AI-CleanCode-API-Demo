namespace WorkItems.WorkItemLifecycle;

/// <summary>
/// 定義逾期判定與通知意圖建立所需的持久化操作。
/// </summary>
public interface IOverdueWorkItemStore
{
    /// <summary>
    /// 找出指定時間已到期且尚未完成的工作項目。
    /// </summary>
    /// <param name="currentUtc">目前 UTC 時間。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>符合條件且可追蹤變更的工作項目。</returns>
    Task<IReadOnlyList<WorkItem>> FindDueIncompleteAsync(
        DateTimeOffset currentUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// 將通知意圖加入與工作項目狀態相同的儲存批次。
    /// </summary>
    /// <param name="notificationIntent">要建立的通知意圖。</param>
    void AddNotificationIntent(NotificationIntent notificationIntent);

    /// <summary>
    /// 嘗試原子儲存工作項目狀態與通知意圖。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>儲存成功時為 <see langword="true"/>；發生樂觀並行衝突時為 <see langword="false"/>。</returns>
    Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken);
}

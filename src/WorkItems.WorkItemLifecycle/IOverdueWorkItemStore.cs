using WorkItems.Domain;

namespace WorkItems.WorkItemLifecycle;

/// <summary>
/// 定義逾期生命週期 Use Case 所需的資料操作。
/// </summary>
public interface IOverdueWorkItemStore
{
    /// <summary>
    /// 讀取目前已到期且尚未完成、可由 Use Case 變更的工作項目。
    /// </summary>
    /// <param name="currentUtc">本次判定使用的 UTC 時間。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>符合條件的工作項目。</returns>
    Task<IReadOnlyList<WorkItem>> FindDueIncompleteAsync(
        DateTimeOffset currentUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// 將通知意圖加入與工作項目狀態相同的儲存批次。
    /// </summary>
    /// <param name="notificationOutbox">要建立的通知意圖。</param>
    void AddNotificationOutbox(NotificationOutbox notificationOutbox);

    /// <summary>
    /// 原子儲存狀態與通知意圖；並行衝突時捨棄目前追蹤內容。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>成功儲存時為 <see langword="true"/>；發生並行衝突時為 <see langword="false"/>。</returns>
    Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken);
}

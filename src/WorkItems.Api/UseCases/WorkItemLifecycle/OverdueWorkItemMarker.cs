namespace WorkItems.Api.UseCases.WorkItemLifecycle;

/// <summary>
/// 定義逾期處理 Use Case 需要的狀態與通知意圖原子保存能力。
/// </summary>
public interface IOverdueWorkItemMarker
{
    /// <summary>
    /// 將目前已到期且未完成的工作項目標記為逾期，並建立對應通知 Outbox。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>本次實際轉換狀態的工作項目數。</returns>
    Task<int> MarkDueWorkItemsOverdueAndCreateNotificationOutboxesAsync(
        CancellationToken cancellationToken);
}

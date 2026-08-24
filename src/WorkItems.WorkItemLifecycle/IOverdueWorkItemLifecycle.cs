namespace WorkItems.WorkItemLifecycle;

/// <summary>
/// 定義逾期判定與通知意圖建立的 Use Case。
/// </summary>
public interface IOverdueWorkItemLifecycle
{
    /// <summary>
    /// 將目前已到期且尚未完成的工作項目轉為逾期，並建立通知意圖。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>本次狀態轉換摘要。</returns>
    Task<OverdueWorkItemLifecycleSummary> ProcessAsync(
        CancellationToken cancellationToken);
}

/// <summary>
/// 表示一次逾期判定與通知意圖建立的結果。
/// </summary>
/// <param name="ProcessedCount">本次實際轉換狀態的工作項目數。</param>
public sealed record OverdueWorkItemLifecycleSummary(int ProcessedCount);

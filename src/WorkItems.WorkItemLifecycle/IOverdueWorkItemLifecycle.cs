namespace WorkItems.WorkItemLifecycle;

/// <summary>
/// 定義逾期判定、狀態轉換與通知意圖建立的 Use Case。
/// </summary>
public interface IOverdueWorkItemLifecycle
{
    /// <summary>
    /// 處理目前已到期且尚未完成的工作項目，並原子儲存狀態與通知意圖。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>本次實際完成狀態轉換的數量。</returns>
    Task<OverdueLifecycleSummary> ProcessAsync(CancellationToken cancellationToken);
}

/// <summary>
/// 表示一次逾期生命週期處理的結果。
/// </summary>
/// <param name="ProcessedCount">本次實際完成狀態轉換的工作項目數。</param>
public sealed record OverdueLifecycleSummary(int ProcessedCount);

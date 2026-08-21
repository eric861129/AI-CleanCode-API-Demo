using WorkItems.Domain.Models;

namespace WorkItems.Application;

/// <summary>
/// 定義逾期處理流程需要的工作項目持久化能力。
/// </summary>
public interface IWorkItemStore
{
    /// <summary>
    /// 讀取目前已到期且尚未完成的工作項目。
    /// </summary>
    /// <param name="currentUtc">目前 UTC 時間。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>符合既有逾期處理條件的工作項目。</returns>
    Task<IReadOnlyList<WorkItem>> FindDueIncompleteAsync(
        DateTimeOffset currentUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// 儲存逾期處理流程已造成的狀態變更。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    Task PersistChangesAsync(CancellationToken cancellationToken);
}

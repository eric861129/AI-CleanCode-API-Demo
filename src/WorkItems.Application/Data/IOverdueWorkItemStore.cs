using WorkItems.Domain.Models;

namespace WorkItems.Application.Data;

/// <summary>
/// 定義逾期處理流程需要的工作項目資料存取能力。
/// </summary>
public interface IOverdueWorkItemStore
{
    /// <summary>
    /// 取得目前已到期且尚未完成的工作項目。
    /// </summary>
    /// <param name="currentUtc">目前 UTC 時間。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>符合逾期處理條件的工作項目。</returns>
    Task<IReadOnlyList<WorkItem>> FindDueIncompleteAsync(
        DateTimeOffset currentUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// 儲存逾期處理流程造成的狀態變更。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

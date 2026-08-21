using Microsoft.EntityFrameworkCore;
using WorkItems.Application.Data;
using WorkItems.Domain.Models;

namespace WorkItems.Infrastructure.Data;

/// <summary>
/// 使用 EF Core 提供逾期處理流程需要的資料存取。
/// </summary>
public sealed class EfOverdueWorkItemStore(WorkItemsDbContext database) : IOverdueWorkItemStore
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkItem>> FindDueIncompleteAsync(
        DateTimeOffset currentUtc,
        CancellationToken cancellationToken)
    {
        // 不可排除已是 Overdue 的項目；重複執行仍須再次嘗試通知。
        return await database.WorkItems
            .Where(workItem => workItem.Status != "Completed" && workItem.DueAtUtc <= currentUtc)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await database.SaveChangesAsync(cancellationToken);
    }
}

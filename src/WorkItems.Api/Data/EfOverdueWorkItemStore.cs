using Microsoft.EntityFrameworkCore;
using WorkItems.Domain;
using WorkItems.WorkItemLifecycle;

namespace WorkItems.Api.Data;

/// <summary>
/// 使用目前 API DbContext 實作逾期生命週期所需的資料操作。
/// </summary>
public sealed class EfOverdueWorkItemStore(WorkItemsDbContext database)
    : IOverdueWorkItemStore
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkItem>> FindDueIncompleteAsync(
        DateTimeOffset currentUtc,
        CancellationToken cancellationToken)
    {
        // 不可排除已是 Overdue 的項目；重複執行仍須保留既有查詢語意。
        return await database.WorkItems
            .Where(workItem =>
                workItem.Status != "Completed" &&
                workItem.DueAtUtc <= currentUtc)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void AddNotificationOutbox(NotificationOutbox notificationOutbox)
    {
        database.NotificationOutboxes.Add(notificationOutbox);
    }

    /// <inheritdoc />
    public async Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            database.ChangeTracker.Clear();
            return false;
        }
    }
}

using Microsoft.EntityFrameworkCore;
using WorkItems.Api.Models;
using WorkItems.WorkItemLifecycle;

namespace WorkItems.Api.Data;

/// <summary>
/// 使用同一個 EF Core 變更追蹤批次保存逾期狀態與通知意圖。
/// </summary>
public sealed class EfCoreOverdueWorkItemStore(WorkItemsDbContext database)
    : IOverdueWorkItemStore
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkItem>> FindDueIncompleteAsync(
        DateTimeOffset currentUtc,
        CancellationToken cancellationToken)
    {
        // 不可排除已是 Overdue 的項目；重複執行仍須再次判斷既有狀態。
        return await database.WorkItems
            .Where(workItem => workItem.Status != "Completed" && workItem.DueAtUtc <= currentUtc)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void AddNotificationIntent(NotificationIntent notificationIntent)
    {
        database.NotificationOutboxes.Add(NotificationOutbox.Create(notificationIntent));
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

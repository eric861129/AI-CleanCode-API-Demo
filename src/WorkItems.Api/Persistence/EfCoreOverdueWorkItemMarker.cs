using Microsoft.EntityFrameworkCore;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using WorkItems.Api.UseCases.WorkItemLifecycle;
using WorkItems.ServiceLevel;

namespace WorkItems.Api.Persistence;

/// <summary>
/// 使用 EF Core 判定到期項目，並以同一次 Save 原子保存逾期狀態與通知意圖。
/// </summary>
public sealed class EfCoreOverdueWorkItemMarker(
    WorkItemsDbContext database,
    TimeProvider timeProvider,
    ServiceLevelEscalationPolicy serviceLevelEscalationPolicy,
    AssignmentManagementEscalationPolicy assignmentManagementEscalationPolicy)
    : IOverdueWorkItemMarker
{
    /// <inheritdoc />
    public async Task<int> MarkDueWorkItemsOverdueAndCreateNotificationOutboxesAsync(
        CancellationToken cancellationToken)
    {
        var currentUtc = timeProvider.GetUtcNow();
        var dueIncompleteWorkItems = await FindDueIncompleteWorkItemsAsync(
            currentUtc,
            cancellationToken);
        var processedCount = ProcessDueIncompleteWorkItems(
            dueIncompleteWorkItems,
            currentUtc);

        try
        {
            await database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            database.ChangeTracker.Clear();
            processedCount = 0;
        }

        return processedCount;
    }

    private async Task<List<WorkItem>> FindDueIncompleteWorkItemsAsync(
        DateTimeOffset currentUtc,
        CancellationToken cancellationToken)
    {
        // 保留既有查詢語意；是否發生狀態轉換仍由 WorkItem 判斷。
        return await database.WorkItems
            .Where(workItem => workItem.Status != "Completed" && workItem.DueAtUtc <= currentUtc)
            .ToListAsync(cancellationToken);
    }

    private int ProcessDueIncompleteWorkItems(
        IReadOnlyCollection<WorkItem> dueIncompleteWorkItems,
        DateTimeOffset currentUtc)
    {
        var processedCount = 0;

        foreach (var workItem in dueIncompleteWorkItems)
        {
            if (ProcessDueIncompleteWorkItem(workItem, currentUtc))
            {
                processedCount++;
            }
        }

        return processedCount;
    }

    private bool ProcessDueIncompleteWorkItem(
        WorkItem workItem,
        DateTimeOffset currentUtc)
    {
        var overdueStatusChanged = workItem.MarkOverdue();

        // CQS 例外：狀態轉換命令會回傳是否發生變更，供處理筆數與 Outbox 建立判斷使用。
        var requiresEscalationNotification =
            serviceLevelEscalationPolicy.RequiresEscalationNotification(
                workItem.Priority,
                workItem.DueAtUtc,
                currentUtc) ||
            assignmentManagementEscalationPolicy.RequiresEscalationNotification(
                workItem.Assignee,
                workItem.DueAtUtc,
                currentUtc);

        if (overdueStatusChanged)
        {
            database.NotificationOutboxes.Add(NotificationOutbox.Create(
                workItem.Id,
                requiresEscalationNotification ? "Escalation" : "Overdue",
                currentUtc));
        }

        return overdueStatusChanged;
    }
}

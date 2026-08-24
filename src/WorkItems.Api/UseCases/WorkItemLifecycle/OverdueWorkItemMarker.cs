using Microsoft.EntityFrameworkCore;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using WorkItems.ServiceLevel;

namespace WorkItems.Api.UseCases.WorkItemLifecycle;

/// <summary>
/// 判定已到期且未完成的工作項目，並原子保存逾期狀態與通知 Outbox。
/// </summary>
public sealed class OverdueWorkItemMarker(
    WorkItemsDbContext database,
    TimeProvider timeProvider,
    ServiceLevelEscalationPolicy serviceLevelEscalationPolicy,
    AssignmentManagementEscalationPolicy assignmentManagementEscalationPolicy)
{
    /// <summary>
    /// 將目前已到期且未完成的工作項目標記為逾期，並建立對應通知 Outbox。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>本次實際轉換狀態的工作項目數。</returns>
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

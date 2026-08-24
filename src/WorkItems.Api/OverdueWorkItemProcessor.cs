using Microsoft.EntityFrameworkCore;
using WorkItems.Api.Contracts;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using WorkItems.Api.Policies;
using WorkItems.ServiceLevel;

namespace WorkItems.Api;

/// <summary>
/// 定義處理到期未完成工作項目的共用入口。
/// </summary>
public interface IOverdueWorkItemProcessor
{
    /// <summary>
    /// 處理目前已到期且尚未完成的工作項目。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>本次狀態轉換與通知嘗試摘要。</returns>
    Task<ProcessOverdueResponse> ProcessAsync(CancellationToken cancellationToken);
}

/// <summary>
/// 處理到期未完成工作項目的狀態轉換、通知與摘要。
/// </summary>
public sealed class OverdueWorkItemProcessor(
    WorkItemsDbContext database,
    INotificationOutboxDispatcher notificationOutboxDispatcher,
    TimeProvider timeProvider,
    ServiceLevelEscalationPolicy serviceLevelEscalationPolicy,
    AssignmentManagementEscalationPolicy assignmentManagementEscalationPolicy)
    : IOverdueWorkItemProcessor
{
    /// <summary>
    /// 處理目前已到期且尚未完成的工作項目。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>本次狀態轉換與通知嘗試摘要。</returns>
    public async Task<ProcessOverdueResponse> ProcessAsync(CancellationToken cancellationToken)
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

        var dispatchSummary = await notificationOutboxDispatcher.DispatchPendingAsync(
            cancellationToken);

        return new ProcessOverdueResponse(
            processedCount,
            dispatchSummary.NotificationAttemptCount,
            dispatchSummary.NotificationFailureCount,
            dispatchSummary.FailedNotificationWorkItemIds);
    }

    private async Task<List<WorkItem>> FindDueIncompleteWorkItemsAsync(
        DateTimeOffset currentUtc,
        CancellationToken cancellationToken)
    {
        // 不可排除已是 Overdue 的項目；重複執行仍須再次嘗試通知。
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

        // CQS 例外：固定的傳送命令邊界會回傳成功狀態，供失敗統計使用。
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

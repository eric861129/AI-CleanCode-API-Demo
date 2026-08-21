using WorkItems.Application.Data;
using WorkItems.Application.Notifications;
using WorkItems.Domain.Models;
using WorkItems.Domain.Policies;

namespace WorkItems.Application;

/// <summary>
/// 處理到期未完成工作項目的狀態轉換、通知與摘要。
/// </summary>
public sealed class OverdueWorkItemProcessor(
    IOverdueWorkItemStore workItemStore,
    IWorkItemNotificationSender notificationSender,
    TimeProvider timeProvider,
    ServiceLevelEscalationPolicy serviceLevelEscalationPolicy,
    AssignmentManagementEscalationPolicy assignmentManagementEscalationPolicy)
{
    /// <summary>
    /// 處理目前已到期且尚未完成的工作項目。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>本次狀態轉換與通知嘗試摘要。</returns>
    public async Task<ProcessOverdueResult> ProcessAsync(CancellationToken cancellationToken)
    {
        var currentUtc = timeProvider.GetUtcNow();
        var dueIncompleteWorkItems = await workItemStore.FindDueIncompleteAsync(
            currentUtc,
            cancellationToken);
        var processingSummary = await ProcessDueIncompleteWorkItemsAsync(
            dueIncompleteWorkItems,
            currentUtc,
            cancellationToken);

        // 通知必須先於狀態儲存；即使通知回報失敗，仍須儲存 Overdue 狀態。
        await workItemStore.SaveChangesAsync(cancellationToken);

        return processingSummary;
    }

    private async Task<ProcessOverdueResult> ProcessDueIncompleteWorkItemsAsync(
        IReadOnlyCollection<WorkItem> dueIncompleteWorkItems,
        DateTimeOffset currentUtc,
        CancellationToken cancellationToken)
    {
        var processingResults = new List<DueIncompleteWorkItemProcessingResult>(
            dueIncompleteWorkItems.Count);

        foreach (var workItem in dueIncompleteWorkItems)
        {
            var processingResult = await ProcessDueIncompleteWorkItemAsync(
                workItem,
                currentUtc,
                cancellationToken);
            processingResults.Add(processingResult);
        }

        return new ProcessOverdueResult(
            processingResults.Count(result => result.OverdueStatusChanged),
            processingResults.Count,
            processingResults.Count(result => !result.NotificationSucceeded),
            processingResults
                .Where(result => !result.NotificationSucceeded)
                .Select(result => result.WorkItemId)
                .ToArray());
    }

    private async Task<DueIncompleteWorkItemProcessingResult> ProcessDueIncompleteWorkItemAsync(
        WorkItem workItem,
        DateTimeOffset currentUtc,
        CancellationToken cancellationToken)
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

        var notificationSucceeded = requiresEscalationNotification
                ? await notificationSender.SendEscalationAsync(workItem, cancellationToken)
                : await notificationSender.SendOverdueAsync(workItem, cancellationToken);

        return new DueIncompleteWorkItemProcessingResult(
            workItem.Id,
            overdueStatusChanged,
            notificationSucceeded);
    }

    private sealed record DueIncompleteWorkItemProcessingResult(
        Guid WorkItemId,
        bool OverdueStatusChanged,
        bool NotificationSucceeded);
}

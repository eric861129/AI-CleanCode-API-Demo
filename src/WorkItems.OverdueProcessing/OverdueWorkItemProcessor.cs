using Microsoft.EntityFrameworkCore;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using WorkItems.Api.Policies;

namespace WorkItems.Api;

/// <summary>
/// 處理到期未完成工作項目的狀態轉換、通知與摘要。
/// </summary>
public sealed class OverdueWorkItemProcessor(
    WorkItemsDbContext database,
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
    public async Task<OverdueWorkItemProcessingSummary> ProcessAsync(
        CancellationToken cancellationToken)
    {
        var currentUtc = timeProvider.GetUtcNow();
        var dueIncompleteWorkItems = await FindDueIncompleteWorkItemsAsync(
            currentUtc,
            cancellationToken);
        var processingSummary = await ProcessDueIncompleteWorkItemsAsync(
            dueIncompleteWorkItems,
            currentUtc,
            cancellationToken);

        // 通知必須先於狀態儲存；即使通知回報失敗，仍須儲存 Overdue 狀態。
        await database.SaveChangesAsync(cancellationToken);

        return processingSummary;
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

    private async Task<OverdueWorkItemProcessingSummary> ProcessDueIncompleteWorkItemsAsync(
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

        return new OverdueWorkItemProcessingSummary(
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

/// <summary>
/// 表示逾期功能完成一次處理後的結果。
/// </summary>
/// <param name="ProcessedCount">本次實際轉換狀態的工作項目數。</param>
/// <param name="NotificationAttemptCount">本次呼叫通知 Gateway 的次數。</param>
/// <param name="NotificationFailureCount">本次通知失敗的次數。</param>
/// <param name="FailedNotificationWorkItemIds">依通知嘗試順序排列的失敗工作項目識別碼。</param>
public sealed record OverdueWorkItemProcessingSummary(
    int ProcessedCount,
    int NotificationAttemptCount,
    int NotificationFailureCount,
    Guid[] FailedNotificationWorkItemIds);

using Microsoft.EntityFrameworkCore;
using WorkItems.Api.Contracts;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using WorkItems.Api.Notifications;

namespace WorkItems.Api;

/// <summary>
/// 處理到期未完成工作項目的狀態轉換、通知與摘要。
/// </summary>
/// <param name="database">工作項目資料庫。</param>
/// <param name="notificationGateway">逾期通知傳送入口。</param>
/// <param name="timeProvider">提供本次處理使用的目前時間。</param>
/// <param name="escalationPolicies">由組合點提供的升級通知規則集合。</param>
public sealed class OverdueWorkItemProcessor(
    WorkItemsDbContext database,
    INotificationGateway notificationGateway,
    TimeProvider timeProvider,
    IEnumerable<IEscalationPolicy> escalationPolicies)
{
    private readonly IReadOnlyCollection<IEscalationPolicy> escalationPolicies =
        escalationPolicies.ToArray();

    /// <summary>
    /// 使用系列行為基準的升級規則初始化處理器。
    /// </summary>
    /// <param name="database">工作項目資料庫。</param>
    /// <param name="notificationGateway">逾期通知傳送入口。</param>
    /// <param name="timeProvider">提供本次處理使用的目前時間。</param>
    public OverdueWorkItemProcessor(
        WorkItemsDbContext database,
        INotificationGateway notificationGateway,
        TimeProvider timeProvider)
        : this(
            database,
            notificationGateway,
            timeProvider,
            [new HighPriority24HourEscalationPolicy()])
    {
    }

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

    private async Task<ProcessOverdueResponse> ProcessDueIncompleteWorkItemsAsync(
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

        return new ProcessOverdueResponse(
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
        var notificationSucceeded = escalationPolicies.Any(
            policy => policy.RequiresEscalation(workItem, currentUtc))
                ? await notificationGateway.SendEscalationAsync(workItem, cancellationToken)
                : await notificationGateway.SendOverdueAsync(workItem, cancellationToken);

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

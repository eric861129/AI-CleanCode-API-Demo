using WorkItems.ServiceLevel;

namespace WorkItems.WorkItemLifecycle;

/// <summary>
/// 執行工作項目逾期判定、狀態轉換與通知意圖建立。
/// </summary>
public sealed class OverdueWorkItemLifecycle(
    IOverdueWorkItemStore store,
    TimeProvider timeProvider,
    ServiceLevelEscalationPolicy serviceLevelEscalationPolicy,
    AssignmentManagementEscalationPolicy assignmentManagementEscalationPolicy)
    : IOverdueWorkItemLifecycle
{
    /// <inheritdoc />
    public async Task<OverdueWorkItemLifecycleSummary> ProcessAsync(
        CancellationToken cancellationToken)
    {
        var currentUtc = timeProvider.GetUtcNow();
        var dueIncompleteWorkItems = await store.FindDueIncompleteAsync(
            currentUtc,
            cancellationToken);
        var processedCount = ProcessDueIncompleteWorkItems(
            dueIncompleteWorkItems,
            currentUtc);

        if (!await store.TrySaveChangesAsync(cancellationToken))
        {
            processedCount = 0;
        }

        return new OverdueWorkItemLifecycleSummary(processedCount);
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
            store.AddNotificationIntent(NotificationIntent.Create(
                workItem.Id,
                requiresEscalationNotification ? "Escalation" : "Overdue",
                currentUtc));
        }

        return overdueStatusChanged;
    }
}

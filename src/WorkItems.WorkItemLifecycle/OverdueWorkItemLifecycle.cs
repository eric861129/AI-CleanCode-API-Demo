using WorkItems.Domain;
using WorkItems.ServiceLevel;

namespace WorkItems.WorkItemLifecycle;

/// <summary>
/// 判定逾期工作項目、轉換狀態並建立通知 Outbox。
/// </summary>
public sealed class OverdueWorkItemLifecycle(
    IOverdueWorkItemStore store,
    TimeProvider timeProvider,
    ServiceLevelEscalationPolicy serviceLevelEscalationPolicy,
    AssignmentManagementEscalationPolicy assignmentManagementEscalationPolicy)
    : IOverdueWorkItemLifecycle
{
    /// <inheritdoc />
    public async Task<OverdueLifecycleSummary> ProcessAsync(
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

        return new OverdueLifecycleSummary(processedCount);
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
            store.AddNotificationOutbox(NotificationOutbox.Create(
                workItem.Id,
                requiresEscalationNotification ? "Escalation" : "Overdue",
                currentUtc));
        }

        return overdueStatusChanged;
    }
}

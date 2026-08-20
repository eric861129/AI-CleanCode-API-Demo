using WorkItems.Api.Models;

namespace WorkItems.Api.EscalationRules;

/// <summary>
/// 尚未指派的工作項目一到期時要求升級通知。
/// </summary>
public sealed class UnassignedWorkItemEscalationRule : IWorkItemEscalationRule
{
    /// <inheritdoc />
    public bool RequiresEscalation(WorkItem workItem, DateTimeOffset currentUtc) =>
        string.IsNullOrWhiteSpace(workItem.Assignee) &&
        workItem.DueAtUtc <= currentUtc;
}

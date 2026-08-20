using WorkItems.Api.Models;

namespace WorkItems.Api.Escalation;

/// <summary>
/// 由派工管理負責人維護：尚未指派的工作項目一到期就使用升級通知。
/// </summary>
public sealed class UnassignedWorkItemEscalationRule : IEscalationRule
{
    /// <inheritdoc />
    public bool RequiresEscalation(WorkItem workItem, DateTimeOffset currentUtc) =>
        string.IsNullOrWhiteSpace(workItem.Assignee) &&
        workItem.DueAtUtc <= currentUtc;
}

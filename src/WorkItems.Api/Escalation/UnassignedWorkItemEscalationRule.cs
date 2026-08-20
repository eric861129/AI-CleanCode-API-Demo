using WorkItems.Api.Models;

namespace WorkItems.Api.Escalation;

/// <summary>
/// 套用派工管理負責人維護的未指派工作項目升級政策。
/// </summary>
public sealed class UnassignedWorkItemEscalationRule : IEscalationRule
{
    /// <inheritdoc />
    public bool RequiresEscalation(WorkItem workItem, DateTimeOffset currentUtc) =>
        string.IsNullOrWhiteSpace(workItem.Assignee) &&
        workItem.DueAtUtc <= currentUtc;
}

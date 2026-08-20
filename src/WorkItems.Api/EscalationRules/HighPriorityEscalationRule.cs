using WorkItems.Api.Models;

namespace WorkItems.Api.EscalationRules;

/// <summary>
/// 高優先序工作項目逾期滿二十四小時時要求升級通知。
/// </summary>
public sealed class HighPriorityEscalationRule : IWorkItemEscalationRule
{
    /// <inheritdoc />
    public bool RequiresEscalation(WorkItem workItem, DateTimeOffset currentUtc) =>
        string.Equals(workItem.Priority, "High", StringComparison.Ordinal) &&
        workItem.DueAtUtc <= currentUtc.AddHours(-24);
}

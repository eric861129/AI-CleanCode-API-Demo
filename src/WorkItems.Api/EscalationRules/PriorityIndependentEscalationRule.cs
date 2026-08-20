using WorkItems.Api.Models;

namespace WorkItems.Api.EscalationRules;

/// <summary>
/// 工作項目不分優先序逾期滿七十二小時時要求升級通知。
/// </summary>
public sealed class PriorityIndependentEscalationRule : IWorkItemEscalationRule
{
    /// <inheritdoc />
    public bool RequiresEscalation(WorkItem workItem, DateTimeOffset currentUtc) =>
        workItem.DueAtUtc <= currentUtc.AddHours(-72);
}

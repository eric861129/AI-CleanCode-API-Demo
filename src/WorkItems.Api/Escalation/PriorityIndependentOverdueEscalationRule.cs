using WorkItems.Api.Models;

namespace WorkItems.Api.Escalation;

/// <summary>
/// 由服務等級政策負責人維護：工作項目不分優先序逾期滿七十二小時後使用升級通知。
/// </summary>
public sealed class PriorityIndependentOverdueEscalationRule : IEscalationRule
{
    private static readonly TimeSpan EscalationDelay = TimeSpan.FromHours(72);

    /// <inheritdoc />
    public bool RequiresEscalation(WorkItem workItem, DateTimeOffset currentUtc) =>
        workItem.DueAtUtc <= currentUtc.Subtract(EscalationDelay);
}

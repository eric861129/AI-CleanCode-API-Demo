using WorkItems.Api.Models;

namespace WorkItems.Api.Escalation;

/// <summary>
/// 由服務等級政策負責人維護：高優先序工作項目逾期滿二十四小時後使用升級通知。
/// </summary>
public sealed class HighPriorityOverdueEscalationRule : IEscalationRule
{
    private static readonly TimeSpan EscalationDelay = TimeSpan.FromHours(24);

    /// <inheritdoc />
    public bool RequiresEscalation(WorkItem workItem, DateTimeOffset currentUtc) =>
        string.Equals(workItem.Priority, "High", StringComparison.Ordinal) &&
        workItem.DueAtUtc <= currentUtc.Subtract(EscalationDelay);
}

using WorkItems.Api.Models;

namespace WorkItems.Api.Escalation;

/// <summary>
/// 套用服務等級政策負責人維護的逾期升級門檻。
/// </summary>
public sealed class ServiceLevelEscalationRule : IEscalationRule
{
    /// <inheritdoc />
    public bool RequiresEscalation(WorkItem workItem, DateTimeOffset currentUtc)
    {
        var reachedPriorityIndependentEscalationThreshold =
            workItem.DueAtUtc <= currentUtc.AddHours(-72);
        var reachedHighPriorityEscalationThreshold =
            string.Equals(workItem.Priority, "High", StringComparison.Ordinal) &&
            workItem.DueAtUtc <= currentUtc.AddHours(-24);

        return reachedPriorityIndependentEscalationThreshold ||
               reachedHighPriorityEscalationThreshold;
    }
}

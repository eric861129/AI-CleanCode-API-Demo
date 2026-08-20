using WorkItems.Api.Models;

namespace WorkItems.Api.Policies;

/// <summary>
/// 判斷工作項目是否符合服務等級負責人維護的升級通知門檻。
/// </summary>
public sealed class ServiceLevelEscalationPolicy
{
    /// <summary>
    /// 判斷指定工作項目是否已達服務等級升級通知門檻。
    /// </summary>
    /// <param name="workItem">要判斷的工作項目。</param>
    /// <param name="currentUtc">目前 UTC 時間。</param>
    /// <returns>符合服務等級升級通知門檻時為 <see langword="true"/>。</returns>
    public bool RequiresEscalationNotification(
        WorkItem workItem,
        DateTimeOffset currentUtc)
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

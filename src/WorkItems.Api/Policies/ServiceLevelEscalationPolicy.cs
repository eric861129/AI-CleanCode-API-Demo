namespace WorkItems.Api.Policies;

/// <summary>
/// 封裝服務等級政策負責人維護的逾期升級政策。
/// </summary>
public sealed class ServiceLevelEscalationPolicy
{
    /// <summary>
    /// 判斷工作項目是否已達服務等級的升級通知門檻。
    /// </summary>
    /// <param name="priority">工作項目優先序。</param>
    /// <param name="dueAtUtc">工作項目的 UTC 到期時間。</param>
    /// <param name="currentUtc">目前 UTC 時間。</param>
    /// <returns>已達任一服務等級門檻時為 <see langword="true"/>。</returns>
    public bool RequiresEscalation(
        string priority,
        DateTimeOffset dueAtUtc,
        DateTimeOffset currentUtc)
    {
        var reachedPriorityIndependentEscalationThreshold =
            dueAtUtc <= currentUtc.AddHours(-72);
        var reachedHighPriorityEscalationThreshold =
            string.Equals(priority, "High", StringComparison.Ordinal) &&
            dueAtUtc <= currentUtc.AddHours(-24);

        return reachedPriorityIndependentEscalationThreshold ||
               reachedHighPriorityEscalationThreshold;
    }
}

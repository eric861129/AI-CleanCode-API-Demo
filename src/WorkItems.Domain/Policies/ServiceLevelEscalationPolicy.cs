namespace WorkItems.Domain.Policies;

/// <summary>
/// 判斷服務等級政策是否要求使用升級通知。
/// </summary>
public sealed class ServiceLevelEscalationPolicy
{
    /// <summary>
    /// 判斷工作項目是否已達服務等級政策的升級門檻。
    /// </summary>
    /// <param name="priority">工作項目優先序。</param>
    /// <param name="dueAtUtc">工作項目的 UTC 到期時間。</param>
    /// <param name="currentUtc">目前 UTC 時間。</param>
    /// <returns>需要使用升級通知時為 <see langword="true"/>。</returns>
    public bool RequiresEscalationNotification(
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

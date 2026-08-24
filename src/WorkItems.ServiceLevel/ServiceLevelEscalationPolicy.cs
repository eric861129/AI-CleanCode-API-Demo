namespace WorkItems.ServiceLevel;

/// <summary>
/// 判斷工作項目是否已達服務等級升級門檻。
/// </summary>
public static class ServiceLevelEscalationPolicy
{
    /// <summary>
    /// 判斷指定優先序與到期時間是否需要升級通知。
    /// </summary>
    /// <param name="priority">工作項目優先序。</param>
    /// <param name="dueAtUtc">UTC 到期時間。</param>
    /// <param name="currentUtc">判斷當下的 UTC 時間。</param>
    /// <returns>已達任一服務等級升級門檻時為 <see langword="true"/>。</returns>
    public static bool RequiresEscalation(
        string priority,
        DateTimeOffset dueAtUtc,
        DateTimeOffset currentUtc)
    {
        var reachedPriorityIndependentThreshold = dueAtUtc <= currentUtc.AddHours(-72);
        var reachedHighPriorityThreshold =
            string.Equals(priority, "High", StringComparison.Ordinal) &&
            dueAtUtc <= currentUtc.AddHours(-24);

        return reachedPriorityIndependentThreshold || reachedHighPriorityThreshold;
    }
}

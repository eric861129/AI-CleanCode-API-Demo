namespace WorkItems.ServiceLevel;

/// <summary>
/// 表示服務等級規則決定的通知層級。
/// </summary>
public enum NotificationLevel
{
    /// <summary>
    /// 一般逾期通知。
    /// </summary>
    Regular,

    /// <summary>
    /// 升級通知。
    /// </summary>
    Escalation
}

/// <summary>
/// 判定逾期工作項目的服務等級通知層級。
/// </summary>
public static class ServiceLevelNotificationRule
{
    /// <summary>
    /// 依優先序與逾期時間判定通知層級。
    /// </summary>
    /// <param name="priority">工作項目優先序。</param>
    /// <param name="dueAtUtc">UTC 到期時間。</param>
    /// <param name="currentUtc">判定當下的 UTC 時間。</param>
    /// <returns>服務等級規則決定的通知層級。</returns>
    public static NotificationLevel Determine(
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
               reachedHighPriorityEscalationThreshold
            ? NotificationLevel.Escalation
            : NotificationLevel.Regular;
    }
}

using WorkItems.Api.Models;

namespace WorkItems.Api.Notifications;

/// <summary>
/// 定義工作項目是否需要升級通知的規則。
/// </summary>
public interface IEscalationNotificationPolicy
{
    /// <summary>
    /// 判斷指定工作項目在目前時間是否需要升級通知。
    /// </summary>
    /// <param name="workItem">要判斷的工作項目。</param>
    /// <param name="currentUtc">目前 UTC 時間。</param>
    /// <returns>需要升級通知時為 <see langword="true"/>；否則為 <see langword="false"/>。</returns>
    bool RequiresEscalationNotification(WorkItem workItem, DateTimeOffset currentUtc);
}

/// <summary>
/// 高優先序工作項目逾期至少二十四小時時要求升級通知。
/// </summary>
public sealed class HighPriorityAtLeast24HoursOverdueEscalationPolicy
    : IEscalationNotificationPolicy
{
    private static readonly TimeSpan MinimumOverdueDuration = TimeSpan.FromHours(24);

    /// <inheritdoc />
    public bool RequiresEscalationNotification(WorkItem workItem, DateTimeOffset currentUtc) =>
        string.Equals(workItem.Priority, "High", StringComparison.Ordinal) &&
        workItem.DueAtUtc <= currentUtc.Subtract(MinimumOverdueDuration);
}

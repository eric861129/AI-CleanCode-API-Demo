using WorkItems.Api.Models;

namespace WorkItems.Api.Notifications;

/// <summary>
/// 定義一條工作項目升級通知規則。
/// </summary>
public interface IEscalationNotificationRule
{
    /// <summary>
    /// 判斷工作項目在指定時間是否符合升級通知條件。
    /// </summary>
    /// <param name="workItem">要判斷的工作項目。</param>
    /// <param name="currentUtc">本次處理使用的目前 UTC 時間。</param>
    /// <returns>符合規則時為 <see langword="true"/>；否則為 <see langword="false"/>。</returns>
    bool IsSatisfiedBy(WorkItem workItem, DateTimeOffset currentUtc);
}

/// <summary>
/// 判斷高優先序且至少逾期二十四小時的工作項目需要升級通知。
/// </summary>
public sealed class HighPriorityAtLeast24HoursOverdueRule : IEscalationNotificationRule
{
    private static readonly TimeSpan MinimumOverdueDuration = TimeSpan.FromHours(24);

    /// <inheritdoc />
    public bool IsSatisfiedBy(WorkItem workItem, DateTimeOffset currentUtc) =>
        string.Equals(workItem.Priority, "High", StringComparison.Ordinal) &&
        workItem.DueAtUtc <= currentUtc.Subtract(MinimumOverdueDuration);
}

/// <summary>
/// 判斷至少逾期七十二小時的工作項目需要升級通知。
/// </summary>
public sealed class AtLeast72HoursOverdueRule : IEscalationNotificationRule
{
    private static readonly TimeSpan MinimumOverdueDuration = TimeSpan.FromHours(72);

    /// <inheritdoc />
    public bool IsSatisfiedBy(WorkItem workItem, DateTimeOffset currentUtc) =>
        workItem.DueAtUtc <= currentUtc.Subtract(MinimumOverdueDuration);
}

/// <summary>
/// 集中組合所有升級通知規則，並提供單一升級決策入口。
/// </summary>
/// <param name="rules">由依賴注入提供的升級通知規則集合。</param>
public sealed class EscalationNotificationPolicy(IEnumerable<IEscalationNotificationRule> rules)
{
    private readonly IReadOnlyCollection<IEscalationNotificationRule> rules = rules.ToArray();

    /// <summary>
    /// 判斷工作項目是否需要使用升級通知。
    /// </summary>
    /// <param name="workItem">要判斷的工作項目。</param>
    /// <param name="currentUtc">本次處理使用的目前 UTC 時間。</param>
    /// <returns>任一規則符合時為 <see langword="true"/>；否則為 <see langword="false"/>。</returns>
    public bool RequiresEscalation(WorkItem workItem, DateTimeOffset currentUtc) =>
        rules.Any(rule => rule.IsSatisfiedBy(workItem, currentUtc));

    internal static EscalationNotificationPolicy CreateSeriesBehaviorBaseline() =>
        new(
        [
            new HighPriorityAtLeast24HoursOverdueRule(),
            new AtLeast72HoursOverdueRule()
        ]);
}

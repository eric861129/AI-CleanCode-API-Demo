using WorkItems.Api.Models;

namespace WorkItems.Api.Notifications;

/// <summary>
/// 定義工作項目是否需要升級通知的判斷規則。
/// </summary>
public interface IEscalationPolicy
{
    /// <summary>
    /// 判斷指定工作項目在目前時間是否需要升級通知。
    /// </summary>
    /// <param name="workItem">已到期且尚未完成的工作項目。</param>
    /// <param name="currentUtc">本次處理作業固定使用的 UTC 時間。</param>
    /// <returns>需要升級通知時為 <see langword="true"/>；否則為 <see langword="false"/>。</returns>
    bool RequiresEscalation(WorkItem workItem, DateTimeOffset currentUtc);
}

/// <summary>
/// 判斷高優先序且已逾期至少二十四小時的升級通知規則。
/// </summary>
public sealed class HighPriority24HourEscalationPolicy : IEscalationPolicy
{
    private const double RequiredOverdueHours = 24;

    /// <inheritdoc />
    public bool RequiresEscalation(WorkItem workItem, DateTimeOffset currentUtc) =>
        string.Equals(workItem.Priority, "High", StringComparison.Ordinal) &&
        workItem.DueAtUtc <= currentUtc.AddHours(-RequiredOverdueHours);
}

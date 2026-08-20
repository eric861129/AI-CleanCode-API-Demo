using WorkItems.Api.Models;

namespace WorkItems.Api.Escalation;

/// <summary>
/// 定義工作項目是否需要升級通知的單一政策規則。
/// </summary>
public interface IEscalationRule
{
    /// <summary>
    /// 判斷工作項目在指定時間是否需要升級通知。
    /// </summary>
    /// <param name="workItem">要判斷的工作項目。</param>
    /// <param name="currentUtc">目前 UTC 時間。</param>
    /// <returns>符合規則時為 <see langword="true"/>；否則為 <see langword="false"/>。</returns>
    bool RequiresEscalation(WorkItem workItem, DateTimeOffset currentUtc);
}

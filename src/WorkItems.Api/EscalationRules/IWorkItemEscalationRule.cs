using WorkItems.Api.Models;

namespace WorkItems.Api.EscalationRules;

/// <summary>
/// 定義工作項目是否需要使用升級通知的判斷規則。
/// </summary>
public interface IWorkItemEscalationRule
{
    /// <summary>
    /// 判斷指定工作項目在目前時間是否需要使用升級通知。
    /// </summary>
    /// <param name="workItem">要判斷的工作項目。</param>
    /// <param name="currentUtc">目前 UTC 時間。</param>
    /// <returns>需要使用升級通知時為 <see langword="true"/>。</returns>
    bool RequiresEscalation(WorkItem workItem, DateTimeOffset currentUtc);
}

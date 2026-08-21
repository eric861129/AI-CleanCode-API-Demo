using WorkItems.Domain.Policies;

namespace WorkItems.ServiceLevelReporter;

/// <summary>
/// 使用共用服務等級政策產生工作項目的升級分類。
/// </summary>
public sealed class ServiceLevelReport
{
    private readonly ServiceLevelEscalationPolicy escalationPolicy = new();

    /// <summary>
    /// 依服務等級政策取得升級分類。
    /// </summary>
    /// <param name="priority">工作項目優先序。</param>
    /// <param name="dueAtUtc">工作項目的 UTC 到期時間。</param>
    /// <param name="currentUtc">目前 UTC 時間。</param>
    /// <returns>需要升級時為 Escalation，否則為 Regular。</returns>
    public string Classify(
        string priority,
        DateTimeOffset dueAtUtc,
        DateTimeOffset currentUtc) =>
        escalationPolicy.RequiresEscalationNotification(priority, dueAtUtc, currentUtc)
            ? "Escalation"
            : "Regular";
}

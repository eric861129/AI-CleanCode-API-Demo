namespace WorkItems.Api.Policies;

/// <summary>
/// 封裝派工管理負責人維護的逾期升級政策。
/// </summary>
public sealed class AssignmentManagementEscalationPolicy
{
    /// <summary>
    /// 判斷尚未指派的工作項目是否已到期而需要升級通知。
    /// </summary>
    /// <param name="assignee">工作項目負責人。</param>
    /// <param name="dueAtUtc">工作項目的 UTC 到期時間。</param>
    /// <param name="currentUtc">目前 UTC 時間。</param>
    /// <returns>尚未指派且已到期時為 <see langword="true"/>。</returns>
    public bool RequiresEscalation(
        string? assignee,
        DateTimeOffset dueAtUtc,
        DateTimeOffset currentUtc) =>
        string.IsNullOrWhiteSpace(assignee) && dueAtUtc <= currentUtc;
}

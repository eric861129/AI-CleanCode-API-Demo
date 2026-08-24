namespace WorkItems.Api.UseCases.WorkItemLifecycle;

/// <summary>
/// 判斷派工管理政策是否要求使用升級通知。
/// </summary>
public sealed class AssignmentManagementEscalationPolicy
{
    /// <summary>
    /// 判斷尚未指派的工作項目是否已到期。
    /// </summary>
    /// <param name="assignee">工作項目負責人。</param>
    /// <param name="dueAtUtc">工作項目的 UTC 到期時間。</param>
    /// <param name="currentUtc">目前 UTC 時間。</param>
    /// <returns>需要使用升級通知時為 <see langword="true"/>。</returns>
    public bool RequiresEscalationNotification(
        string? assignee,
        DateTimeOffset dueAtUtc,
        DateTimeOffset currentUtc) =>
        string.IsNullOrWhiteSpace(assignee) && dueAtUtc <= currentUtc;
}

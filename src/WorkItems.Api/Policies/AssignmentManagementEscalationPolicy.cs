using WorkItems.Api.Models;

namespace WorkItems.Api.Policies;

/// <summary>
/// 判斷工作項目是否符合派工管理負責人維護的升級通知政策。
/// </summary>
public sealed class AssignmentManagementEscalationPolicy
{
    /// <summary>
    /// 判斷未指派的工作項目是否已到期並需要升級通知。
    /// </summary>
    /// <param name="workItem">要判斷的工作項目。</param>
    /// <param name="currentUtc">目前 UTC 時間。</param>
    /// <returns>未指派且已到期時為 <see langword="true"/>。</returns>
    public bool RequiresEscalationNotification(
        WorkItem workItem,
        DateTimeOffset currentUtc) =>
        string.IsNullOrWhiteSpace(workItem.Assignee) &&
        workItem.DueAtUtc <= currentUtc;
}

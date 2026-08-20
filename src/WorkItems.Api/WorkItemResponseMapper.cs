using WorkItems.Api.Contracts;
using WorkItems.Api.Models;

namespace WorkItems.Api;

/// <summary>
/// 將工作項目轉換為 HTTP 回應契約。
/// </summary>
internal static class WorkItemResponseMapper
{
    /// <summary>
    /// 建立不直接暴露 EF Core Entity 的工作項目回應。
    /// </summary>
    /// <param name="item">要轉換的工作項目。</param>
    /// <returns>對外的工作項目回應。</returns>
    internal static WorkItemResponse ToResponse(WorkItem item) =>
        new(
            item.Id,
            item.Title,
            item.Priority,
            item.Status,
            item.DueAtUtc,
            item.Assignee,
            item.CreatedAtUtc);
}

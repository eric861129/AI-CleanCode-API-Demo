using WorkItems.Api.Contracts;
using WorkItems.Api.Data;
using WorkItems.Api.Domain;

namespace WorkItems.Api.Mappings;

/// <summary>
/// 提供工作項目在 Domain、EF Persistence 與 HTTP Response 邊界間的明確轉換。
/// </summary>
public static class WorkItemMappings
{
    /// <summary>
    /// 將 EF Persistence Model 轉換為 Domain Object。
    /// </summary>
    /// <param name="persistenceModel">EF Persistence Model。</param>
    /// <returns>保存相同資料的 Domain Object。</returns>
    public static WorkItem ToDomainObject(this WorkItemEntity persistenceModel) =>
        new(
            persistenceModel.Id,
            persistenceModel.Title,
            ParseKind(persistenceModel.Kind),
            persistenceModel.Priority,
            persistenceModel.Status,
            persistenceModel.DueAtUtc,
            persistenceModel.Assignee,
            persistenceModel.CreatedAtUtc);

    /// <summary>
    /// 將 Domain Object 轉換為新的 EF Persistence Model。
    /// </summary>
    /// <param name="workItem">Domain Object。</param>
    /// <returns>保存相同資料的 EF Persistence Model。</returns>
    public static WorkItemEntity ToPersistenceModel(this WorkItem workItem) =>
        new()
        {
            Id = workItem.Id,
            Title = workItem.Title,
            Kind = workItem.Kind.ToString(),
            Priority = workItem.Priority,
            Status = workItem.Status,
            DueAtUtc = workItem.DueAtUtc,
            Assignee = workItem.Assignee,
            CreatedAtUtc = workItem.CreatedAtUtc
        };

    /// <summary>
    /// 將 Domain Object 的目前資料同步至既有的 EF Persistence Model。
    /// </summary>
    /// <param name="workItem">Domain Object。</param>
    /// <param name="persistenceModel">要同步的 tracked EF Persistence Model。</param>
    public static void ApplyTo(this WorkItem workItem, WorkItemEntity persistenceModel)
    {
        persistenceModel.Id = workItem.Id;
        persistenceModel.Title = workItem.Title;
        persistenceModel.Kind = workItem.Kind.ToString();
        persistenceModel.Priority = workItem.Priority;
        persistenceModel.Status = workItem.Status;
        persistenceModel.DueAtUtc = workItem.DueAtUtc;
        persistenceModel.Assignee = workItem.Assignee;
        persistenceModel.CreatedAtUtc = workItem.CreatedAtUtc;
    }

    /// <summary>
    /// 將 Domain Object 轉換為 HTTP Response DTO。
    /// </summary>
    /// <param name="workItem">Domain Object。</param>
    /// <returns>對外回傳的 Response DTO。</returns>
    public static WorkItemResponse ToResponse(this WorkItem workItem) =>
        new(
            workItem.Id,
            workItem.Title,
            workItem.Kind.ToString(),
            workItem.Priority,
            workItem.Status,
            workItem.DueAtUtc,
            workItem.Assignee,
            workItem.CreatedAtUtc);

    private static WorkItemKind ParseKind(string kind) =>
        kind switch
        {
            "Standard" => WorkItemKind.Standard,
            "Approval" => WorkItemKind.Approval,
            _ => throw new InvalidOperationException($"無法載入工作項目種類：{kind}")
        };
}

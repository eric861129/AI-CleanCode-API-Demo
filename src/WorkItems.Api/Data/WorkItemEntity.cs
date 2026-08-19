namespace WorkItems.Api.Data;

/// <summary>
/// 表示只供 EF Core SQLite 映射與 Change Tracking 使用的工作項目資料。
/// </summary>
public sealed class WorkItemEntity
{
    /// <summary>
    /// 取得或設定工作項目的唯一識別碼。
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// 取得或設定工作項目標題。
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// 取得或設定工作項目種類。
    /// </summary>
    public string Kind { get; set; } = "Standard";

    /// <summary>
    /// 取得或設定優先序。
    /// </summary>
    public string Priority { get; set; } = string.Empty;

    /// <summary>
    /// 取得或設定目前狀態。
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// 取得或設定 UTC 到期時間。
    /// </summary>
    public DateTimeOffset DueAtUtc { get; set; }

    /// <summary>
    /// 取得或設定負責人。
    /// </summary>
    public string? Assignee { get; set; }

    /// <summary>
    /// 取得或設定 UTC 建立時間。
    /// </summary>
    public DateTimeOffset CreatedAtUtc { get; set; }
}

namespace WorkItems.Api.Models;

/// <summary>
/// 表示系列範例中的工作項目資料。
/// </summary>
public sealed class WorkItem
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
    /// 取得或設定優先序。Day 5 基準刻意使用字串保存。
    /// </summary>
    public string Priority { get; set; } = string.Empty;

    /// <summary>
    /// 取得或設定目前狀態。Day 5 基準刻意使用字串保存。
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

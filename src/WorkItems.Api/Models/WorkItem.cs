namespace WorkItems.Api.Models;

/// <summary>
/// 定義工作項目的種類。
/// </summary>
public enum WorkItemKind
{
    /// <summary>
    /// 一般工作項目。
    /// </summary>
    Standard,

    /// <summary>
    /// 完成前必須先指派負責人的簽核工作項目。
    /// </summary>
    Approval
}

/// <summary>
/// 表示系列範例中的工作項目資料。
/// </summary>
public sealed class WorkItem
{
    /// <summary>
    /// 初始化一般工作項目。
    /// </summary>
    public WorkItem()
    {
    }

    /// <summary>
    /// 以指定種類初始化工作項目。
    /// </summary>
    /// <param name="kind">工作項目種類。</param>
    public WorkItem(WorkItemKind kind)
    {
        Kind = kind;
    }

    /// <summary>
    /// 取得或設定工作項目的唯一識別碼。
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// 取得或設定工作項目標題。
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// 取得工作項目種類。
    /// </summary>
    public WorkItemKind Kind { get; private set; } = WorkItemKind.Standard;

    /// <summary>
    /// 取得或設定優先序。系列行為基準刻意使用字串保存。
    /// </summary>
    public string Priority { get; set; } = string.Empty;

    /// <summary>
    /// 取得目前狀態。系列行為基準刻意使用字串保存。
    /// </summary>
    public string Status { get; private set; } = "Open";

    /// <summary>
    /// 取得或設定 UTC 到期時間。
    /// </summary>
    public DateTimeOffset DueAtUtc { get; set; }

    /// <summary>
    /// 取得負責人。
    /// </summary>
    public string? Assignee { get; private set; }

    /// <summary>
    /// 取得或設定 UTC 建立時間。
    /// </summary>
    public DateTimeOffset CreatedAtUtc { get; set; }

    /// <summary>
    /// 指派工作項目負責人，並移除輸入前後空白。
    /// </summary>
    /// <param name="assignee">負責人名稱或識別文字。</param>
    public void AssignTo(string assignee)
    {
        Assignee = assignee.Trim();
    }

    /// <summary>
    /// 嘗試將工作項目標記為完成。
    /// </summary>
    /// <returns>符合目前種類的完成條件時為 <see langword="true"/>；否則為 <see langword="false"/>。</returns>
    public bool TryComplete()
    {
        if (Kind == WorkItemKind.Approval && string.IsNullOrWhiteSpace(Assignee))
        {
            return false;
        }

        Status = "Completed";
        return true;
    }

    /// <summary>
    /// 將狀態尚非 Overdue 的工作項目標記為逾期。
    /// </summary>
    /// <returns>本次有變更狀態時為 <see langword="true"/>；原本已逾期時為 <see langword="false"/>。</returns>
    public bool MarkOverdue()
    {
        if (Status == "Overdue")
        {
            return false;
        }

        Status = "Overdue";
        return true;
    }
}

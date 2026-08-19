namespace WorkItems.Api.Domain;

/// <summary>
/// 定義工作項目的種類。
/// </summary>
public enum WorkItemKind
{
    /// <summary>
    /// 維持既有行為的標準工作項目。
    /// </summary>
    Standard,

    /// <summary>
    /// 完成前必須已有負責人的核准工作項目。
    /// </summary>
    Approval
}

/// <summary>
/// 保存工作項目的領域資料，並封裝既有的狀態轉換行為。
/// </summary>
public sealed class WorkItem
{
    internal WorkItem(
        Guid id,
        string title,
        WorkItemKind kind,
        string priority,
        string status,
        DateTimeOffset dueAtUtc,
        string? assignee,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        Title = title;
        Kind = kind;
        Priority = priority;
        Status = status;
        DueAtUtc = dueAtUtc;
        Assignee = assignee;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>
    /// 取得工作項目的唯一識別碼。
    /// </summary>
    public Guid Id { get; }

    /// <summary>
    /// 取得工作項目標題。
    /// </summary>
    public string Title { get; }

    /// <summary>
    /// 取得工作項目的種類。
    /// </summary>
    public WorkItemKind Kind { get; }

    /// <summary>
    /// 取得優先序。系列行為基準刻意使用字串保存。
    /// </summary>
    public string Priority { get; }

    /// <summary>
    /// 取得目前狀態。系列行為基準刻意使用字串保存。
    /// </summary>
    public string Status { get; private set; }

    /// <summary>
    /// 取得 UTC 到期時間。
    /// </summary>
    public DateTimeOffset DueAtUtc { get; }

    /// <summary>
    /// 取得負責人。
    /// </summary>
    public string? Assignee { get; private set; }

    /// <summary>
    /// 取得 UTC 建立時間。
    /// </summary>
    public DateTimeOffset CreatedAtUtc { get; }

    /// <summary>
    /// 建立狀態為 Open 且尚未指派負責人的工作項目。
    /// </summary>
    /// <param name="id">工作項目識別碼。</param>
    /// <param name="title">工作項目標題。</param>
    /// <param name="kind">工作項目種類。</param>
    /// <param name="priority">優先序。</param>
    /// <param name="dueAtUtc">UTC 到期時間。</param>
    /// <param name="createdAtUtc">UTC 建立時間。</param>
    /// <returns>新建立的工作項目。</returns>
    public static WorkItem Create(
        Guid id,
        string title,
        WorkItemKind kind,
        string priority,
        DateTimeOffset dueAtUtc,
        DateTimeOffset createdAtUtc) =>
        new(id, title, kind, priority, "Open", dueAtUtc, null, createdAtUtc);

    /// <summary>
    /// 指派工作項目的負責人。
    /// </summary>
    /// <param name="assignee">負責人名稱或識別文字。</param>
    public void Assign(string assignee)
    {
        Assignee = assignee;
    }

    /// <summary>
    /// 嘗試將工作項目標記為完成。
    /// </summary>
    /// <returns>符合目前種類的完成條件並已標記完成時為 <see langword="true"/>。</returns>
    public bool TryComplete()
    {
        if (Kind == WorkItemKind.Approval && Assignee is null)
        {
            return false;
        }

        Status = "Completed";
        return true;
    }

    /// <summary>
    /// 將尚未逾期的工作項目標記為逾期。
    /// </summary>
    /// <returns>本次有變更狀態時為 <see langword="true"/>。</returns>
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

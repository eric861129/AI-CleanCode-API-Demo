namespace WorkItems.Api.Domain;

/// <summary>
/// 保存工作項目的領域資料，並封裝既有的狀態轉換行為。
/// </summary>
public sealed class WorkItem
{
    internal WorkItem(
        Guid id,
        string title,
        string priority,
        string status,
        DateTimeOffset dueAtUtc,
        string? assignee,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        Title = title;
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
    /// 取得優先序。系列行為基準刻意使用字串保存。
    /// </summary>
    public string Priority { get; }

    /// <summary>
    /// 取得目前狀態。系列行為基準刻意使用字串保存。
    /// </summary>
    public string Status { get; private set; }

    /// <summary>
    /// 取得目前的 UTC 到期時間。
    /// </summary>
    public DateTimeOffset DueAtUtc { get; private set; }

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
    /// <param name="priority">優先序。</param>
    /// <param name="dueAtUtc">UTC 到期時間。</param>
    /// <param name="createdAtUtc">UTC 建立時間。</param>
    /// <returns>新建立的工作項目。</returns>
    public static WorkItem Create(
        Guid id,
        string title,
        string priority,
        DateTimeOffset dueAtUtc,
        DateTimeOffset createdAtUtc) =>
        new(id, title, priority, "Open", dueAtUtc, null, createdAtUtc);

    /// <summary>
    /// 指派工作項目的負責人。
    /// </summary>
    /// <param name="assignee">負責人名稱或識別文字。</param>
    public void Assign(string assignee)
    {
        Assignee = assignee;
    }

    /// <summary>
    /// 重新排定工作項目的 UTC 到期時間。
    /// </summary>
    /// <param name="dueAtUtc">新的 UTC 到期時間。</param>
    public void Reschedule(DateTimeOffset dueAtUtc)
    {
        DueAtUtc = dueAtUtc;
    }

    /// <summary>
    /// 將工作項目標記為完成。
    /// </summary>
    public void Complete()
    {
        Status = "Completed";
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

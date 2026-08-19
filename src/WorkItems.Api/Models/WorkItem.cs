namespace WorkItems.Api.Models;

/// <summary>
/// 表示可由 EF Core 持久化，並管理既有狀態轉換的工作項目。
/// </summary>
public sealed class WorkItem
{
    private const string OpenStatus = "Open";
    private const string OverdueStatus = "Overdue";
    private const string CompletedStatus = "Completed";

    private WorkItem()
    {
    }

    private WorkItem(
        Guid id,
        string title,
        string priority,
        DateTimeOffset dueAtUtc,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        Title = title.Trim();
        Priority = priority;
        Status = OpenStatus;
        DueAtUtc = dueAtUtc;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>
    /// 取得工作項目的唯一識別碼。
    /// </summary>
    public Guid Id { get; private set; }

    /// <summary>
    /// 取得工作項目標題。
    /// </summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>
    /// 取得優先序。系列行為基準刻意使用字串保存。
    /// </summary>
    public string Priority { get; private set; } = string.Empty;

    /// <summary>
    /// 取得目前狀態。系列行為基準刻意使用字串保存。
    /// </summary>
    public string Status { get; private set; } = string.Empty;

    /// <summary>
    /// 取得 UTC 到期時間。
    /// </summary>
    public DateTimeOffset DueAtUtc { get; private set; }

    /// <summary>
    /// 取得負責人。
    /// </summary>
    public string? Assignee { get; private set; }

    /// <summary>
    /// 取得 UTC 建立時間。
    /// </summary>
    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <summary>
    /// 建立尚未指派且狀態為 Open 的工作項目。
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
        DateTimeOffset createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        if (title.Length > 200)
        {
            throw new ArgumentOutOfRangeException(nameof(title));
        }

        if (priority is not "Normal" and not "High")
        {
            throw new ArgumentException("優先序只接受 Normal 或 High。", nameof(priority));
        }

        if (dueAtUtc == default)
        {
            throw new ArgumentException("到期時間不可為預設值。", nameof(dueAtUtc));
        }

        return new WorkItem(id, title, priority, dueAtUtc, createdAtUtc);
    }

    /// <summary>
    /// 指派工作項目負責人。
    /// </summary>
    /// <param name="assignee">負責人名稱或識別文字。</param>
    public void AssignTo(string assignee)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(assignee);

        if (assignee.Length > 200)
        {
            throw new ArgumentOutOfRangeException(nameof(assignee));
        }

        Assignee = assignee.Trim();
    }

    /// <summary>
    /// 重新排定工作項目的 UTC 到期時間。
    /// </summary>
    /// <param name="dueAtUtc">新的 UTC 到期時間。</param>
    public void Reschedule(DateTimeOffset dueAtUtc)
    {
        if (dueAtUtc == default)
        {
            throw new ArgumentException("到期時間不可為預設值。", nameof(dueAtUtc));
        }

        DueAtUtc = dueAtUtc;
    }

    /// <summary>
    /// 將工作項目標記為完成。
    /// </summary>
    public void Complete()
    {
        Status = CompletedStatus;
    }

    /// <summary>
    /// 將尚未完成的工作項目標記為逾期。
    /// </summary>
    /// <returns>本次有改變狀態時為 <see langword="true"/>；否則為 <see langword="false"/>。</returns>
    public bool MarkOverdue()
    {
        if (Status is OverdueStatus or CompletedStatus)
        {
            return false;
        }

        Status = OverdueStatus;
        return true;
    }
}

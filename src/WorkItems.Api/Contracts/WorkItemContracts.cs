namespace WorkItems.Api.Contracts;

/// <summary>
/// 建立工作項目的輸入資料。
/// </summary>
/// <param name="Title">工作項目標題。</param>
/// <param name="Priority">優先序，目前只接受 Normal 或 High。</param>
/// <param name="DueAtUtc">UTC 到期時間。</param>
public sealed record CreateWorkItemRequest(string Title, string Priority, DateTimeOffset DueAtUtc);

/// <summary>
/// 指派工作項目負責人的輸入資料。
/// </summary>
/// <param name="Assignee">負責人名稱或識別文字。</param>
public sealed record AssignWorkItemRequest(string Assignee);

/// <summary>
/// 重新排定工作項目到期時間的輸入資料。
/// </summary>
/// <param name="DueAtUtc">新的 UTC 到期時間。</param>
public sealed record RescheduleWorkItemRequest(DateTimeOffset DueAtUtc);

/// <summary>
/// 對外回傳的工作項目資料。
/// </summary>
/// <param name="Id">工作項目識別碼。</param>
/// <param name="Title">工作項目標題。</param>
/// <param name="Priority">優先序。</param>
/// <param name="Status">目前狀態。</param>
/// <param name="DueAtUtc">UTC 到期時間。</param>
/// <param name="Assignee">負責人。</param>
/// <param name="CreatedAtUtc">UTC 建立時間。</param>
public sealed record WorkItemResponse(
    Guid Id,
    string Title,
    string Priority,
    string Status,
    DateTimeOffset DueAtUtc,
    string? Assignee,
    DateTimeOffset CreatedAtUtc);

/// <summary>
/// 逾期批次的處理摘要。
/// </summary>
/// <param name="ProcessedCount">本次實際轉換狀態的工作項目數。</param>
/// <param name="NotificationAttemptCount">本次呼叫通知 Gateway 的次數。</param>
/// <param name="NotificationFailureCount">本次通知失敗的次數。</param>
/// <param name="FailedNotificationWorkItemIds">依通知嘗試順序排列的失敗工作項目識別碼。</param>
public sealed record ProcessOverdueResponse(
    int ProcessedCount,
    int NotificationAttemptCount,
    int NotificationFailureCount,
    Guid[] FailedNotificationWorkItemIds);

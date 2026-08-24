namespace WorkItems.Api.Models;

using WorkItems.WorkItemLifecycle;

/// <summary>
/// 保存工作項目狀態轉換所建立的通知意圖。
/// </summary>
public sealed class NotificationOutbox
{
    /// <summary>
    /// 取得通知意圖識別碼。
    /// </summary>
    public Guid Id { get; private set; }

    /// <summary>
    /// 取得關聯的工作項目識別碼。
    /// </summary>
    public Guid WorkItemId { get; private set; }

    /// <summary>
    /// 取得通知類型。
    /// </summary>
    public string NotificationKind { get; private set; } = string.Empty;

    /// <summary>
    /// 取得通知供應商重試時沿用的穩定冪等鍵。
    /// </summary>
    public string IdempotencyKey { get; private set; } = string.Empty;

    /// <summary>
    /// 取得通知意圖狀態。
    /// </summary>
    public string Status { get; private set; } = "Pending";

    /// <summary>
    /// 取得通知意圖的 UTC 建立時間。
    /// </summary>
    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <summary>
    /// 取得下一次符合 Dispatcher 處理資格的 UTC 時間。
    /// </summary>
    public DateTimeOffset NextAttemptAtUtc { get; private set; }

    /// <summary>
    /// 取得目前 Lease 的唯一權杖；尚未被 Dispatcher 取得時為空值。
    /// </summary>
    public Guid? LeaseToken { get; private set; }

    /// <summary>
    /// 取得目前 Lease 的 UTC 到期時間。
    /// </summary>
    public DateTimeOffset? LeaseExpiresAtUtc { get; private set; }

    /// <summary>
    /// 取得已呼叫通知 Gateway 的累計次數。
    /// </summary>
    public int AttemptCount { get; private set; }

    /// <summary>
    /// 取得成功 ACK 的 UTC 時間；尚未成功時為空值。
    /// </summary>
    public DateTimeOffset? SentAtUtc { get; private set; }

    /// <summary>
    /// 建立待傳送的通知意圖。
    /// </summary>
    /// <param name="workItemId">工作項目識別碼。</param>
    /// <param name="notificationKind">通知類型。</param>
    /// <param name="createdAtUtc">UTC 建立時間。</param>
    /// <returns>待傳送的通知意圖。</returns>
    public static NotificationOutbox Create(
        Guid workItemId,
        string notificationKind,
        DateTimeOffset createdAtUtc) =>
        Create(NotificationIntent.Create(workItemId, notificationKind, createdAtUtc));

    /// <summary>
    /// 將 Lifecycle Use Case 建立的通知意圖映射為持久化資料。
    /// </summary>
    /// <param name="notificationIntent">要持久化的通知意圖。</param>
    /// <returns>待傳送的通知 Outbox 資料。</returns>
    public static NotificationOutbox Create(NotificationIntent notificationIntent) =>
        new()
        {
            Id = Guid.NewGuid(),
            WorkItemId = notificationIntent.WorkItemId,
            NotificationKind = notificationIntent.NotificationKind,
            IdempotencyKey = notificationIntent.IdempotencyKey,
            CreatedAtUtc = notificationIntent.CreatedAtUtc,
            NextAttemptAtUtc = notificationIntent.CreatedAtUtc
        };
}

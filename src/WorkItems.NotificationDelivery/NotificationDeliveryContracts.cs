namespace WorkItems.NotificationDelivery;

/// <summary>
/// 定義通知 Outbox 的待傳送訊息處理入口。
/// </summary>
public interface INotificationOutboxDispatcher
{
    /// <summary>
    /// 嘗試取得並傳送目前可處理的待傳送訊息。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>本次實際通知嘗試摘要。</returns>
    Task<NotificationDispatchSummary> DispatchPendingAsync(
        CancellationToken cancellationToken);
}

/// <summary>
/// 表示一次 Outbox 傳送執行的通知統計。
/// </summary>
/// <param name="NotificationAttemptCount">實際呼叫通知 Gateway 的次數。</param>
/// <param name="NotificationFailureCount">沒有取得成功 ACK 的次數。</param>
/// <param name="FailedNotificationWorkItemIds">依失敗嘗試順序排列的工作項目識別碼。</param>
public sealed record NotificationDispatchSummary(
    int NotificationAttemptCount,
    int NotificationFailureCount,
    Guid[] FailedNotificationWorkItemIds);

/// <summary>
/// 表示通知傳送真正需要的工作項目資料。
/// </summary>
/// <param name="Id">工作項目識別碼。</param>
/// <param name="Title">工作項目標題。</param>
public sealed record NotificationWorkItem(Guid Id, string Title);

/// <summary>
/// 表示已由目前 Dispatcher 取得 Lease 的通知訊息。
/// </summary>
/// <param name="MessageId">Outbox 訊息識別碼。</param>
/// <param name="WorkItemId">關聯的工作項目識別碼。</param>
/// <param name="NotificationKind">通知種類。</param>
/// <param name="IdempotencyKey">通知供應商使用的穩定冪等鍵。</param>
/// <param name="AttemptCount">Atomic Claim 後的累計嘗試次數。</param>
/// <param name="WorkItem">通知傳送需要的工作項目資料。</param>
public sealed record ClaimedNotification(
    Guid MessageId,
    Guid WorkItemId,
    string NotificationKind,
    string IdempotencyKey,
    int AttemptCount,
    NotificationWorkItem WorkItem);

/// <summary>
/// 定義通知傳送 Use Case 所需的 Outbox 操作。
/// </summary>
public interface INotificationOutboxStore
{
    /// <summary>
    /// 依建立順序找出指定時間可處理的通知訊息識別碼。
    /// </summary>
    /// <param name="scanUtc">本次掃描的 UTC 時間。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>依處理順序排列的通知訊息識別碼。</returns>
    Task<Guid[]> FindEligibleMessageIdsAsync(
        DateTimeOffset scanUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// 以原子條件更新嘗試取得通知訊息 Lease。
    /// </summary>
    /// <param name="messageId">要取得的通知訊息識別碼。</param>
    /// <param name="leaseToken">本次取得作業使用的唯一 Lease 權杖。</param>
    /// <param name="claimUtc">嘗試取得 Lease 的 UTC 時間。</param>
    /// <param name="leaseExpiresAtUtc">取得成功後的 Lease UTC 到期時間。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>取得成功後的通知資料；資格已被其他 Dispatcher 改變時為空值。</returns>
    Task<ClaimedNotification?> TryClaimAsync(
        Guid messageId,
        Guid leaseToken,
        DateTimeOffset claimUtc,
        DateTimeOffset leaseExpiresAtUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// 以目前 Lease 將通知訊息標記為已傳送。
    /// </summary>
    /// <param name="messageId">通知訊息識別碼。</param>
    /// <param name="leaseToken">目前持有的 Lease 權杖。</param>
    /// <param name="sentAtUtc">收到成功 ACK 的 UTC 時間。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    Task MarkSentAsync(
        Guid messageId,
        Guid leaseToken,
        DateTimeOffset sentAtUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// 以目前 Lease 安排下次嘗試並釋放 Lease。
    /// </summary>
    /// <param name="messageId">通知訊息識別碼。</param>
    /// <param name="leaseToken">目前持有的 Lease 權杖。</param>
    /// <param name="nextAttemptAtUtc">下一次符合處理資格的 UTC 時間。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    Task ScheduleRetryAsync(
        Guid messageId,
        Guid leaseToken,
        DateTimeOffset nextAttemptAtUtc,
        CancellationToken cancellationToken);
}

/// <summary>
/// 定義 Notification Delivery Use Case 可使用的工作項目通知能力。
/// </summary>
public interface IWorkItemNotificationSender
{
    /// <summary>
    /// 傳送工作項目的一般逾期通知。
    /// </summary>
    /// <param name="workItem">通知需要的工作項目資料。</param>
    /// <param name="idempotencyKey">通知供應商用來辨識重試的穩定冪等鍵。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>通知成功時為 <see langword="true"/>；失敗時為 <see langword="false"/>。</returns>
    Task<bool> SendOverdueAsync(
        NotificationWorkItem workItem,
        string idempotencyKey,
        CancellationToken cancellationToken);

    /// <summary>
    /// 傳送工作項目的逾期升級通知。
    /// </summary>
    /// <param name="workItem">通知需要的工作項目資料。</param>
    /// <param name="idempotencyKey">通知供應商用來辨識重試的穩定冪等鍵。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>通知成功時為 <see langword="true"/>；失敗時為 <see langword="false"/>。</returns>
    Task<bool> SendEscalationAsync(
        NotificationWorkItem workItem,
        string idempotencyKey,
        CancellationToken cancellationToken);
}

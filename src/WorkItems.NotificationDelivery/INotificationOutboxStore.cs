namespace WorkItems.NotificationDelivery;

/// <summary>
/// 表示取得 Lease 後可傳送的通知資料。
/// </summary>
/// <param name="WorkItemId">關聯的工作項目識別碼。</param>
/// <param name="NotificationKind">通知種類。</param>
/// <param name="IdempotencyKey">通知供應商使用的穩定冪等鍵。</param>
/// <param name="AttemptCount">Atomic Claim 完成後的累計嘗試次數。</param>
/// <param name="WorkItem">通知所需的工作項目資料。</param>
public sealed record ClaimedNotification(
    Guid WorkItemId,
    string NotificationKind,
    string IdempotencyKey,
    int AttemptCount,
    NotificationWorkItem WorkItem);

/// <summary>
/// 定義通知傳送 Use Case 所需的 Outbox 原子資料操作。
/// </summary>
public interface INotificationOutboxStore
{
    /// <summary>依既有排序讀取目前符合處理資格的通知識別碼。</summary>
    Task<Guid[]> FindEligibleMessageIdsAsync(
        DateTimeOffset scanUtc,
        CancellationToken cancellationToken);

    /// <summary>以原子條件更新取得通知 Lease 並累加嘗試次數。</summary>
    Task<bool> TryClaimAsync(
        Guid messageId,
        Guid leaseToken,
        DateTimeOffset claimUtc,
        DateTimeOffset leaseExpiresAtUtc,
        CancellationToken cancellationToken);

    /// <summary>取得由指定 Lease 擁有的通知及其工作項目資料。</summary>
    Task<ClaimedNotification> GetClaimedNotificationAsync(
        Guid messageId,
        Guid leaseToken,
        CancellationToken cancellationToken);

    /// <summary>在仍持有指定 Lease 時將通知標記為已傳送。</summary>
    Task MarkSentAsync(
        Guid messageId,
        Guid leaseToken,
        DateTimeOffset sentAtUtc,
        CancellationToken cancellationToken);

    /// <summary>在仍持有指定 Lease 時安排下次嘗試並釋放 Lease。</summary>
    Task ScheduleRetryAsync(
        Guid messageId,
        Guid leaseToken,
        DateTimeOffset nextAttemptAtUtc,
        CancellationToken cancellationToken);
}

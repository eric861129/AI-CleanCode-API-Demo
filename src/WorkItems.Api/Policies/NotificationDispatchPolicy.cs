namespace WorkItems.Api.Policies;

/// <summary>
/// 表示通知傳送時要使用的通知路由。
/// </summary>
public enum NotificationDeliveryRoute
{
    /// <summary>
    /// 使用一般逾期通知。
    /// </summary>
    Overdue,

    /// <summary>
    /// 使用升級通知。
    /// </summary>
    Escalation
}

/// <summary>
/// 表示通知嘗試完成後要套用的 Outbox 狀態動作。
/// </summary>
public enum NotificationDispatchCompletion
{
    /// <summary>
    /// 將通知意圖標記為已傳送。
    /// </summary>
    MarkSent,

    /// <summary>
    /// 保留待傳送狀態並釋放目前 Lease。
    /// </summary>
    ReleaseLease
}

/// <summary>
/// 封裝通知傳送生命週期中不需要基礎設施的決策。
/// </summary>
public sealed class NotificationDispatchPolicy
{
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan FirstEscalationRetryDelay = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan LaterEscalationRetryDelay = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan FirstOverdueRetryDelay = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan LaterOverdueRetryDelay = TimeSpan.FromMinutes(60);

    /// <summary>
    /// 計算取得通知意圖後的 Lease 到期時間。
    /// </summary>
    /// <param name="claimUtc">取得 Lease 的 UTC 時間。</param>
    /// <returns>Lease 的 UTC 到期時間。</returns>
    public DateTimeOffset CalculateLeaseExpiration(DateTimeOffset claimUtc) =>
        claimUtc.Add(LeaseDuration);

    /// <summary>
    /// 依通知種類與本次嘗試次數計算一般失敗後的下一次可處理時間。
    /// </summary>
    /// <param name="notificationKind">通知意圖保存的通知種類。</param>
    /// <param name="attemptCount">Atomic Claim 增加後的累計嘗試次數。</param>
    /// <param name="failureUtc">確認本次嘗試失敗的 UTC 時間。</param>
    /// <returns>下一次可處理此通知的 UTC 時間。</returns>
    public DateTimeOffset CalculateNextAttemptAtUtc(
        string notificationKind,
        int attemptCount,
        DateTimeOffset failureUtc)
    {
        var retryDelay = (notificationKind, attemptCount) switch
        {
            ("Escalation", 1) => FirstEscalationRetryDelay,
            ("Escalation", _) => LaterEscalationRetryDelay,
            (_, 1) => FirstOverdueRetryDelay,
            _ => LaterOverdueRetryDelay
        };

        return failureUtc.Add(retryDelay);
    }

    /// <summary>
    /// 依既有通知種類選擇傳送路由。
    /// </summary>
    /// <param name="notificationKind">通知意圖保存的通知種類。</param>
    /// <returns>要使用的通知路由。</returns>
    public NotificationDeliveryRoute SelectDeliveryRoute(string notificationKind) =>
        notificationKind == "Escalation"
            ? NotificationDeliveryRoute.Escalation
            : NotificationDeliveryRoute.Overdue;

    /// <summary>
    /// 依通知供應商是否確認成功決定 Outbox 後續動作。
    /// </summary>
    /// <param name="acknowledged">通知供應商是否回傳成功確認。</param>
    /// <returns>要套用的 Outbox 狀態動作。</returns>
    public NotificationDispatchCompletion DecideCompletion(bool acknowledged) =>
        acknowledged
            ? NotificationDispatchCompletion.MarkSent
            : NotificationDispatchCompletion.ReleaseLease;
}

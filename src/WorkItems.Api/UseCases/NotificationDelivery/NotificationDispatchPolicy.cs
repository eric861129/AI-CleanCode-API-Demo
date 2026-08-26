namespace WorkItems.Api.UseCases.NotificationDelivery;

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
    /// 將通知意圖標記為已耗盡重試次數。
    /// </summary>
    MarkExhausted,

    /// <summary>
    /// 保留待傳送狀態、安排下次處理時間並釋放目前 Lease。
    /// </summary>
    ScheduleRetry
}

/// <summary>
/// 封裝通知傳送生命週期中不需要基礎設施的決策。
/// </summary>
public sealed class NotificationDispatchPolicy(NotificationRetryOptions retryOptions)
{
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan EscalationFirstRetryDelay = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan EscalationSubsequentRetryDelay = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan OverdueFirstRetryDelay = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan OverdueSubsequentRetryDelay = TimeSpan.FromMinutes(60);

    /// <summary>
    /// 計算取得通知意圖後的 Lease 到期時間。
    /// </summary>
    /// <param name="claimUtc">取得 Lease 的 UTC 時間。</param>
    /// <returns>Lease 的 UTC 到期時間。</returns>
    public DateTimeOffset CalculateLeaseExpiration(DateTimeOffset claimUtc) =>
        claimUtc.Add(LeaseDuration);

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
    /// 依通知種類與本次嘗試次數計算一般失敗後的下一次處理時間。
    /// </summary>
    /// <param name="notificationKind">通知意圖保存的通知種類。</param>
    /// <param name="attemptCount">Atomic Claim 完成後的累計嘗試次數。</param>
    /// <param name="failureUtc">本次通知失敗的 UTC 時間。</param>
    /// <returns>下一次符合處理資格的 UTC 時間。</returns>
    public DateTimeOffset CalculateNextAttemptAtUtc(
        string notificationKind,
        int attemptCount,
        DateTimeOffset failureUtc)
    {
        var isFirstAttempt = attemptCount == 1;
        var retryDelay = SelectDeliveryRoute(notificationKind) switch
        {
            NotificationDeliveryRoute.Escalation when isFirstAttempt =>
                EscalationFirstRetryDelay,
            NotificationDeliveryRoute.Escalation => EscalationSubsequentRetryDelay,
            NotificationDeliveryRoute.Overdue when isFirstAttempt => OverdueFirstRetryDelay,
            _ => OverdueSubsequentRetryDelay
        };

        return failureUtc.Add(retryDelay);
    }

    /// <summary>
    /// 依既有通知供應商確認結果決定 Outbox 後續動作。
    /// </summary>
    /// <param name="acknowledged">通知供應商是否回傳成功確認。</param>
    /// <returns>要套用的既有 Outbox 狀態動作。</returns>
    public NotificationDispatchCompletion DecideCompletion(bool acknowledged) =>
        acknowledged
            ? NotificationDispatchCompletion.MarkSent
            : NotificationDispatchCompletion.ScheduleRetry;

    /// <summary>
    /// 依通知供應商確認結果、累計嘗試次數與重試設定決定 Outbox 後續動作。
    /// </summary>
    /// <param name="acknowledged">通知供應商是否回傳成功確認。</param>
    /// <param name="attemptCount">Atomic Claim 完成後的累計嘗試次數。</param>
    /// <returns>要套用的 Outbox 狀態動作。</returns>
    public NotificationDispatchCompletion DecideCompletion(
        bool acknowledged,
        int attemptCount)
    {
        if (acknowledged)
        {
            return NotificationDispatchCompletion.MarkSent;
        }

        return retryOptions.EnableExhaustion &&
            attemptCount >= retryOptions.MaximumAttempts
                ? NotificationDispatchCompletion.MarkExhausted
                : NotificationDispatchCompletion.ScheduleRetry;
    }
}

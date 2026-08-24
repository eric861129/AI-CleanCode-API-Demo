using WorkItems.Notifications.Contracts;

namespace WorkItems.Api.UseCases.NotificationDelivery;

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
    /// 保留待傳送狀態、安排下次處理時間並釋放目前 Lease。
    /// </summary>
    ScheduleRetry
}

/// <summary>
/// 封裝通知傳送生命週期與跨界派送決策。
/// </summary>
public sealed class NotificationDispatchPolicy(
    INotificationDeliveryProvider notificationProvider)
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
    public NotificationDeliveryKind SelectDeliveryRoute(string notificationKind) =>
        notificationKind == "Escalation"
            ? NotificationDeliveryKind.Escalation
            : NotificationDeliveryKind.Overdue;

    /// <summary>
    /// 將既有通知意圖與工作項目資料對應成穩定契約，並交給通知供應端傳送。
    /// </summary>
    /// <param name="notificationKind">通知意圖保存的通知種類。</param>
    /// <param name="workItemId">工作項目識別碼。</param>
    /// <param name="title">工作項目標題。</param>
    /// <param name="idempotencyKey">通知重試時沿用的穩定冪等鍵。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>取得成功 ACK 時為 <see langword="true"/>；否則為 <see langword="false"/>。</returns>
    public Task<bool> DeliverAsync(
        string notificationKind,
        Guid workItemId,
        string title,
        string idempotencyKey,
        CancellationToken cancellationToken) =>
        notificationProvider.DeliverAsync(
            new NotificationDeliveryRequest(
                workItemId,
                title,
                SelectDeliveryRoute(notificationKind),
                idempotencyKey),
            cancellationToken);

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
            NotificationDeliveryKind.Escalation when isFirstAttempt =>
                EscalationFirstRetryDelay,
            NotificationDeliveryKind.Escalation => EscalationSubsequentRetryDelay,
            NotificationDeliveryKind.Overdue when isFirstAttempt => OverdueFirstRetryDelay,
            _ => OverdueSubsequentRetryDelay
        };

        return failureUtc.Add(retryDelay);
    }

    /// <summary>
    /// 依通知供應商是否確認成功決定 Outbox 後續動作。
    /// </summary>
    /// <param name="acknowledged">通知供應商是否回傳成功確認。</param>
    /// <returns>要套用的 Outbox 狀態動作。</returns>
    public NotificationDispatchCompletion DecideCompletion(bool acknowledged) =>
        acknowledged
            ? NotificationDispatchCompletion.MarkSent
            : NotificationDispatchCompletion.ScheduleRetry;
}

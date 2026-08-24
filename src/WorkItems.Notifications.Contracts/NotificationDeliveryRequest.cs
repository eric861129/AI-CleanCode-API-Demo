namespace WorkItems.Notifications.Contracts;

/// <summary>
/// 表示通知供應端要處理的通知種類。
/// </summary>
public enum NotificationDeliveryKind
{
    /// <summary>
    /// 一般逾期通知。
    /// </summary>
    Overdue,

    /// <summary>
    /// 逾期升級通知。
    /// </summary>
    Escalation
}

/// <summary>
/// 表示跨越通知 Plugin 邊界所需的傳送資料。
/// </summary>
/// <param name="WorkItemId">工作項目識別碼。</param>
/// <param name="Title">工作項目標題。</param>
/// <param name="Kind">通知種類。</param>
/// <param name="IdempotencyKey">通知重試時沿用的穩定冪等鍵。</param>
public sealed record NotificationDeliveryRequest(
    Guid WorkItemId,
    string Title,
    NotificationDeliveryKind Kind,
    string IdempotencyKey);

/// <summary>
/// 定義通知傳送政策可使用的穩定供應端契約。
/// </summary>
public interface INotificationDeliveryProvider
{
    /// <summary>
    /// 傳送指定通知，並回報供應端是否確認成功。
    /// </summary>
    /// <param name="delivery">通知傳送所需的簡單資料。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>取得成功 ACK 時為 <see langword="true"/>；否則為 <see langword="false"/>。</returns>
    Task<bool> DeliverAsync(
        NotificationDeliveryRequest delivery,
        CancellationToken cancellationToken);
}

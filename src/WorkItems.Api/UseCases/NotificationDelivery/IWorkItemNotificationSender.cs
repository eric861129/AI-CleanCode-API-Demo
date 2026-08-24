using WorkItems.Api.Models;

namespace WorkItems.Api.UseCases.NotificationDelivery;

/// <summary>
/// 定義通知傳送 Use Case 需要的工作項目通知能力。
/// </summary>
public interface IWorkItemNotificationSender
{
    /// <summary>
    /// 傳送工作項目的一般逾期通知。
    /// </summary>
    /// <param name="workItem">要通知的工作項目。</param>
    /// <param name="idempotencyKey">通知供應商用來辨識重試的穩定冪等鍵。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>通知成功時為 <see langword="true"/>；失敗時為 <see langword="false"/>。</returns>
    Task<bool> SendOverdueAsync(
        WorkItem workItem,
        string idempotencyKey,
        CancellationToken cancellationToken);

    /// <summary>
    /// 傳送工作項目的逾期升級通知。
    /// </summary>
    /// <param name="workItem">要通知的工作項目。</param>
    /// <param name="idempotencyKey">通知供應商用來辨識重試的穩定冪等鍵。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>通知成功時為 <see langword="true"/>；失敗時為 <see langword="false"/>。</returns>
    Task<bool> SendEscalationAsync(
        WorkItem workItem,
        string idempotencyKey,
        CancellationToken cancellationToken);
}

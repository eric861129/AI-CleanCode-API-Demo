using WorkItems.Api.UseCases.NotificationDelivery;
using WorkItems.SimulatedExternalNotificationSdk;

namespace WorkItems.Api.Notifications;

/// <summary>
/// 將逾期通知 Port 翻譯成模擬外部通知 SDK 的單一傳送操作。
/// </summary>
public sealed class SimulatedExternalNotificationSender(
    SimulatedExternalNotificationClient client) : IWorkItemNotificationSender
{
    /// <inheritdoc />
    public Task<bool> SendOverdueAsync(
        WorkItemNotification workItem,
        string idempotencyKey,
        CancellationToken cancellationToken) =>
        SendAsync(
            workItem,
            idempotencyKey,
            "work-item-overdue",
            cancellationToken);

    /// <inheritdoc />
    public Task<bool> SendEscalationAsync(
        WorkItemNotification workItem,
        string idempotencyKey,
        CancellationToken cancellationToken) =>
        SendAsync(
            workItem,
            idempotencyKey,
            "work-item-overdue-escalation",
            cancellationToken);

    private async Task<bool> SendAsync(
        WorkItemNotification workItem,
        string idempotencyKey,
        string notificationCode,
        CancellationToken cancellationToken)
    {
        var request = new SimulatedExternalNotificationRequest(
            idempotencyKey,
            notificationCode,
            workItem.Assignee ?? "unassigned",
            workItem.Title);
        SimulatedExternalNotificationResponse response;
        try
        {
            response = await client.SendAsync(request, cancellationToken);
        }
        catch (SimulatedExternalNotificationProviderException)
        {
            return false;
        }

        return response.StatusCode is
            SimulatedExternalNotificationStatusCode.Accepted or
            SimulatedExternalNotificationStatusCode.DuplicateRequest;
    }
}

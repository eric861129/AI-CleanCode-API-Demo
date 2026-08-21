using Microsoft.Extensions.Options;
using WorkItems.Api.Models;
using WorkItems.Api.Notifications;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationGatewayTests
{
    [Theory]
    [InlineData("Demo", "Overdue")]
    [InlineData("Demo", "Escalation")]
    [InlineData("Queued", "Overdue")]
    [InlineData("Queued", "Escalation")]
    public async Task Provider_OrdinaryTitle_ReturnsSuccessForNotificationRole(
        string provider,
        string notificationRole)
    {
        var gateway = CreateGateway(provider);
        var sendNotification = SelectNotificationRole(gateway, notificationRole);

        var succeeded = await sendNotification(
            CreateWorkItem("一般通知"),
            TestContext.Current.CancellationToken);

        Assert.True(succeeded);
    }

    [Theory]
    [InlineData("Demo", "Overdue")]
    [InlineData("Demo", "Escalation")]
    [InlineData("Queued", "Overdue")]
    [InlineData("Queued", "Escalation")]
    public async Task Provider_TitleContainsFailureMarker_ReturnsFailureForNotificationRole(
        string provider,
        string notificationRole)
    {
        var gateway = CreateGateway(provider);
        var sendNotification = SelectNotificationRole(gateway, notificationRole);

        var succeeded = await sendNotification(
            CreateWorkItem("一般通知 [notify-fail]"),
            TestContext.Current.CancellationToken);

        Assert.False(succeeded);
    }

    [Theory]
    [InlineData("Demo", "Overdue")]
    [InlineData("Demo", "Escalation")]
    [InlineData("Queued", "Overdue")]
    [InlineData("Queued", "Escalation")]
    public async Task Provider_CanceledToken_PropagatesCancellationForNotificationRole(
        string provider,
        string notificationRole)
    {
        var gateway = CreateGateway(provider);
        var sendNotification = SelectNotificationRole(gateway, notificationRole);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var exception = await Assert.ThrowsAsync<OperationCanceledException>(
            () => sendNotification(CreateWorkItem("取消通知"), cancellation.Token));

        Assert.Equal(cancellation.Token, exception.CancellationToken);
    }

    private static INotificationGateway CreateGateway(string provider) =>
        provider switch
        {
            "Demo" => new DemoNotificationGateway(
                Options.Create(new DemoNotificationOptions())),
            "Queued" => new QueuedNotificationGateway(),
            _ => throw new ArgumentOutOfRangeException(
                nameof(provider),
                provider,
                "未知的通知 Provider。")
        };

    private static Func<WorkItem, CancellationToken, Task<bool>> SelectNotificationRole(
        INotificationGateway gateway,
        string notificationRole) =>
        notificationRole switch
        {
            "Overdue" => ((IOverdueNotificationSender)gateway).SendOverdueAsync,
            "Escalation" => ((IEscalationNotificationSender)gateway).SendEscalationAsync,
            _ => throw new ArgumentOutOfRangeException(
                nameof(notificationRole),
                notificationRole,
                "未知的通知角色。")
        };

    private static WorkItem CreateWorkItem(string title) =>
        new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Priority = "Normal",
            DueAtUtc = DateTimeOffset.UtcNow,
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-1)
        };
}

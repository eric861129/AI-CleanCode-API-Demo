using WorkItems.Api.Notifications;
using WorkItems.Api.UseCases.NotificationDelivery;
using WorkItems.SimulatedExternalNotificationSdk;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class SimulatedExternalNotificationSenderTests
{
    [Fact]
    public async Task SendOverdueAsync_WhenSdkAccepts_ReturnsSuccess()
    {
        var sender = new SimulatedExternalNotificationSender(
            new SimulatedExternalNotificationClient());

        var succeeded = await sender.SendOverdueAsync(
            CreateNotification("SDK 接受逾期通知"),
            "adapter-accepted",
            TestContext.Current.CancellationToken);

        Assert.True(succeeded);
    }

    [Fact]
    public async Task SendOverdueAsync_WhenSdkReportsDuplicate_ReturnsSuccess()
    {
        var sender = new SimulatedExternalNotificationSender(
            new SimulatedExternalNotificationClient());
        var notification = CreateNotification("SDK 重複逾期通知");

        var firstSucceeded = await sender.SendOverdueAsync(
            notification,
            "adapter-duplicate",
            TestContext.Current.CancellationToken);
        var retrySucceeded = await sender.SendOverdueAsync(
            notification,
            "adapter-duplicate",
            TestContext.Current.CancellationToken);

        Assert.True(firstSucceeded);
        Assert.True(retrySucceeded);
    }

    [Fact]
    public async Task SendOverdueAsync_WhenSdkProviderFails_ReturnsFailure()
    {
        var sender = new SimulatedExternalNotificationSender(
            new SimulatedExternalNotificationClient());

        var succeeded = await sender.SendOverdueAsync(
            CreateNotification("[sdk-provider-fail] Adapter 轉譯 Provider 例外"),
            "adapter-provider-failure",
            TestContext.Current.CancellationToken);

        Assert.False(succeeded);
    }

    [Fact]
    public async Task SendOverdueAsync_WhenSdkRejects_ReturnsFailure()
    {
        var sender = new SimulatedExternalNotificationSender(
            new SimulatedExternalNotificationClient());

        var succeeded = await sender.SendOverdueAsync(
            CreateNotification("[sdk-reject] Adapter 轉譯拒絕狀態"),
            "adapter-rejected",
            TestContext.Current.CancellationToken);

        Assert.False(succeeded);
    }

    [Fact]
    public async Task SendEscalationAsync_WhenSdkAccepts_ReturnsSuccess()
    {
        var sender = new SimulatedExternalNotificationSender(
            new SimulatedExternalNotificationClient());

        var succeeded = await sender.SendEscalationAsync(
            CreateNotification("SDK 接受升級通知"),
            "adapter-escalation",
            TestContext.Current.CancellationToken);

        Assert.True(succeeded);
    }

    [Fact]
    public async Task SendOverdueAsync_WithCanceledToken_PropagatesCancellation()
    {
        var sender = new SimulatedExternalNotificationSender(
            new SimulatedExternalNotificationClient());
        using var cancellationSource = new CancellationTokenSource();
        await cancellationSource.CancelAsync();

        var exception = await Assert.ThrowsAsync<OperationCanceledException>(
            () => sender.SendOverdueAsync(
                CreateNotification("Adapter 取消通知"),
                "adapter-canceled",
                cancellationSource.Token));

        Assert.Equal(cancellationSource.Token, exception.CancellationToken);
    }

    private static WorkItemNotification CreateNotification(string title) =>
        new(
            Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            title,
            "Normal",
            new DateTimeOffset(2026, 9, 1, 8, 0, 0, TimeSpan.Zero),
            "owner@example.test");
}

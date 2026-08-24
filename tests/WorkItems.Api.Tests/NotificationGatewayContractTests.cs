using WorkItems.NotificationContracts;
using WorkItems.NotificationProviders;
using Xunit;

namespace WorkItems.Api.Tests;

public abstract class NotificationGatewayContractTests
{
    protected abstract IWorkItemNotificationSender CreateSender();

    [Fact]
    public async Task SendOverdueAsync_WithRegularTitle_ReturnsSuccess()
    {
        var sender = CreateSender();

        var succeeded = await sender.SendOverdueAsync(
            CreateNotification("一般逾期通知"),
            TestContext.Current.CancellationToken);

        Assert.True(succeeded);
    }

    [Fact]
    public async Task SendEscalationAsync_WithRegularTitle_ReturnsSuccess()
    {
        var sender = CreateSender();

        var succeeded = await sender.SendEscalationAsync(
            CreateNotification("升級通知"),
            TestContext.Current.CancellationToken);

        Assert.True(succeeded);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SendAsync_WithFailureMarker_ReturnsFailure(bool sendEscalation)
    {
        var sender = CreateSender();
        var notification = CreateNotification("[notify-fail] 決定性失敗");

        var succeeded = sendEscalation
            ? await sender.SendEscalationAsync(
                notification,
                TestContext.Current.CancellationToken)
            : await sender.SendOverdueAsync(
                notification,
                TestContext.Current.CancellationToken);

        Assert.False(succeeded);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SendAsync_WithCanceledToken_PropagatesCancellation(bool sendEscalation)
    {
        var sender = CreateSender();
        using var cancellationSource = new CancellationTokenSource();
        await cancellationSource.CancelAsync();

        var exception = await Assert.ThrowsAsync<OperationCanceledException>(
            () => sendEscalation
                ? sender.SendEscalationAsync(
                    CreateNotification("取消升級通知"),
                    cancellationSource.Token)
                : sender.SendOverdueAsync(
                    CreateNotification("取消一般通知"),
                    cancellationSource.Token));

        Assert.Equal(cancellationSource.Token, exception.CancellationToken);
    }

    private static WorkItemNotification CreateNotification(string title) =>
        new(title, "test-key");
}

public sealed class DemoNotificationGatewayContractTests : NotificationGatewayContractTests
{
    protected override IWorkItemNotificationSender CreateSender() =>
        new DemoNotificationGateway("[notify-fail]");
}

public sealed class QueuedNotificationGatewayContractTests : NotificationGatewayContractTests
{
    protected override IWorkItemNotificationSender CreateSender() =>
        new QueuedNotificationGateway("[notify-fail]");
}

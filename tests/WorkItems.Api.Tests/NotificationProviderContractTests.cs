using WorkItems.Notifications.Contracts;
using WorkItems.Notifications.Plugins;
using Xunit;

namespace WorkItems.Api.Tests;

public abstract class NotificationProviderContractTests
{
    protected abstract INotificationDeliveryProvider CreateProvider();

    [Fact]
    public async Task SendOverdueAsync_WithRegularTitle_ReturnsSuccess()
    {
        var provider = CreateProvider();

        var succeeded = await provider.DeliverAsync(
            CreateDelivery("一般逾期通知", NotificationDeliveryKind.Overdue),
            TestContext.Current.CancellationToken);

        Assert.True(succeeded);
    }

    [Fact]
    public async Task SendEscalationAsync_WithRegularTitle_ReturnsSuccess()
    {
        var provider = CreateProvider();

        var succeeded = await provider.DeliverAsync(
            CreateDelivery("升級通知", NotificationDeliveryKind.Escalation),
            TestContext.Current.CancellationToken);

        Assert.True(succeeded);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SendAsync_WithFailureMarker_ReturnsFailure(bool sendEscalation)
    {
        var provider = CreateProvider();
        var kind = sendEscalation
            ? NotificationDeliveryKind.Escalation
            : NotificationDeliveryKind.Overdue;

        var succeeded = await provider.DeliverAsync(
            CreateDelivery("[notify-fail] 決定性失敗", kind),
            TestContext.Current.CancellationToken);

        Assert.False(succeeded);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SendAsync_WithCanceledToken_PropagatesCancellation(bool sendEscalation)
    {
        var provider = CreateProvider();
        using var cancellationSource = new CancellationTokenSource();
        await cancellationSource.CancelAsync();
        var kind = sendEscalation
            ? NotificationDeliveryKind.Escalation
            : NotificationDeliveryKind.Overdue;

        var exception = await Assert.ThrowsAsync<OperationCanceledException>(
            () => provider.DeliverAsync(
                CreateDelivery("取消通知", kind),
                cancellationSource.Token));

        Assert.Equal(cancellationSource.Token, exception.CancellationToken);
    }

    private static NotificationDeliveryRequest CreateDelivery(
        string title,
        NotificationDeliveryKind kind) =>
        new(Guid.NewGuid(), title, kind, "test-key");
}

public sealed class DemoNotificationProviderContractTests : NotificationProviderContractTests
{
    protected override INotificationDeliveryProvider CreateProvider() =>
        new DemoNotificationProvider("[notify-fail]");
}

public sealed class QueuedNotificationProviderContractTests : NotificationProviderContractTests
{
    protected override INotificationDeliveryProvider CreateProvider() =>
        new QueuedNotificationProvider("[notify-fail]");
}

using Microsoft.Extensions.Options;
using WorkItems.Api.Models;
using WorkItems.Api.NotificationProviders.Demo;
using WorkItems.Api.NotificationProviders.Queued;
using WorkItems.Api.UseCases.NotificationDelivery;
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
            CreateWorkItem("一般逾期通知"),
            "test-key",
            TestContext.Current.CancellationToken);

        Assert.True(succeeded);
    }

    [Fact]
    public async Task SendEscalationAsync_WithRegularTitle_ReturnsSuccess()
    {
        var sender = CreateSender();

        var succeeded = await sender.SendEscalationAsync(
            CreateWorkItem("升級通知"),
            "test-key",
            TestContext.Current.CancellationToken);

        Assert.True(succeeded);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SendAsync_WithFailureMarker_ReturnsFailure(bool sendEscalation)
    {
        var sender = CreateSender();
        var workItem = CreateWorkItem("[notify-fail] 決定性失敗");

        var succeeded = sendEscalation
            ? await sender.SendEscalationAsync(
                workItem,
                "test-key",
                TestContext.Current.CancellationToken)
            : await sender.SendOverdueAsync(
                workItem,
                "test-key",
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
                    CreateWorkItem("取消升級通知"),
                    "test-key",
                    cancellationSource.Token)
                : sender.SendOverdueAsync(
                    CreateWorkItem("取消一般通知"),
                    "test-key",
                    cancellationSource.Token));

        Assert.Equal(cancellationSource.Token, exception.CancellationToken);
    }

    private static WorkItem CreateWorkItem(string title) =>
        new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Priority = "Normal",
            DueAtUtc = new DateTimeOffset(2026, 9, 1, 8, 0, 0, TimeSpan.Zero),
            CreatedAtUtc = new DateTimeOffset(2026, 8, 31, 8, 0, 0, TimeSpan.Zero)
        };
}

public sealed class DemoNotificationGatewayContractTests : NotificationGatewayContractTests
{
    protected override IWorkItemNotificationSender CreateSender() =>
        new DemoNotificationGateway(Options.Create(new DemoNotificationOptions()));
}

public sealed class QueuedNotificationGatewayContractTests : NotificationGatewayContractTests
{
    protected override IWorkItemNotificationSender CreateSender() =>
        new QueuedNotificationGateway(Options.Create(new QueuedNotificationOptions()));
}

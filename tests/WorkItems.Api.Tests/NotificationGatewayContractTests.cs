using Microsoft.Extensions.Options;
using WorkItems.Api.Models;
using WorkItems.Api.Notifications;
using Xunit;

namespace WorkItems.Api.Tests;

/// <summary>
/// 定義所有通知 Gateway 必須共同遵守的行為契約。
/// </summary>
public abstract class NotificationGatewayContractTests
{
    /// <summary>
    /// 建立本契約要驗證的通知 Gateway。
    /// </summary>
    /// <returns>通知 Gateway。</returns>
    protected abstract INotificationGateway CreateGateway();

    [Fact]
    public async Task SendOverdueAsync_RegularTitle_ReturnsSuccess()
    {
        var gateway = CreateGateway();

        var succeeded = await gateway.SendOverdueAsync(
            CreateWorkItem("一般逾期工作"),
            TestContext.Current.CancellationToken);

        Assert.True(succeeded);
    }

    [Fact]
    public async Task SendEscalationAsync_RegularTitle_ReturnsSuccess()
    {
        var gateway = CreateGateway();

        var succeeded = await gateway.SendEscalationAsync(
            CreateWorkItem("需要升級通知的工作"),
            TestContext.Current.CancellationToken);

        Assert.True(succeeded);
    }

    [Fact]
    public async Task SendOverdueAsync_TitleContainsFailureMarker_ReturnsFailure()
    {
        var gateway = CreateGateway();

        var succeeded = await gateway.SendOverdueAsync(
            CreateWorkItem("一般逾期工作 [notify-fail]"),
            TestContext.Current.CancellationToken);

        Assert.False(succeeded);
    }

    [Fact]
    public async Task SendEscalationAsync_TitleContainsFailureMarker_ReturnsFailure()
    {
        var gateway = CreateGateway();

        var succeeded = await gateway.SendEscalationAsync(
            CreateWorkItem("需要升級通知的工作 [notify-fail]"),
            TestContext.Current.CancellationToken);

        Assert.False(succeeded);
    }

    [Fact]
    public async Task SendOverdueAsync_CancellationRequested_PropagatesCancellation()
    {
        var gateway = CreateGateway();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            gateway.SendOverdueAsync(CreateWorkItem("一般逾期工作"), cancellation.Token));
    }

    [Fact]
    public async Task SendEscalationAsync_CancellationRequested_PropagatesCancellation()
    {
        var gateway = CreateGateway();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            gateway.SendEscalationAsync(CreateWorkItem("需要升級通知的工作"), cancellation.Token));
    }

    private static WorkItem CreateWorkItem(string title) => new()
    {
        Id = Guid.NewGuid(),
        Title = title,
        Priority = "Normal",
        DueAtUtc = new DateTimeOffset(2026, 9, 1, 7, 0, 0, TimeSpan.Zero),
        CreatedAtUtc = new DateTimeOffset(2026, 8, 31, 7, 0, 0, TimeSpan.Zero)
    };
}

/// <summary>
/// 驗證 Demo 通知 Gateway 遵守共用契約。
/// </summary>
public sealed class DemoNotificationGatewayContractTests : NotificationGatewayContractTests
{
    /// <inheritdoc />
    protected override INotificationGateway CreateGateway() =>
        new DemoNotificationGateway(Options.Create(new DemoNotificationOptions()));
}

/// <summary>
/// 驗證 Queued 通知 Gateway 遵守共用契約。
/// </summary>
public sealed class QueuedNotificationGatewayContractTests : NotificationGatewayContractTests
{
    /// <inheritdoc />
    protected override INotificationGateway CreateGateway() =>
        new QueuedNotificationGateway(Options.Create(new QueuedNotificationOptions()));
}

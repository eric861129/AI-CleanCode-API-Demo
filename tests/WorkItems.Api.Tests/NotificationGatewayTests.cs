using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkItems.Api.Models;
using WorkItems.Api.Notifications;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationGatewayTests
{
    [Fact]
    public async Task DemoProvider_SupportsRegularAndEscalationNotificationContract()
    {
        await VerifyNotificationContractAsync(
            new DemoNotificationGateway(CreateOptions()),
            TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task QueuedProvider_SupportsRegularAndEscalationNotificationContract()
    {
        await VerifyNotificationContractAsync(
            new QueuedNotificationGateway(CreateOptions()),
            TestContext.Current.CancellationToken);
    }

    [Fact]
    public void CompositionRoot_WhenProviderIsNotConfigured_UsesDemoProvider()
    {
        using var factory = new WorkItemsApiFactory(useConfiguredNotificationGateway: true);
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();

        var gateway = scope.ServiceProvider.GetRequiredService<INotificationGateway>();

        Assert.IsType<DemoNotificationGateway>(gateway);
    }

    [Fact]
    public void CompositionRoot_WhenProviderIsQueued_UsesQueuedProvider()
    {
        using var factory = new WorkItemsApiFactory(
            useConfiguredNotificationGateway: true,
            configuredNotificationProvider: "Queued");
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();

        var gateway = scope.ServiceProvider.GetRequiredService<INotificationGateway>();

        Assert.IsType<QueuedNotificationGateway>(gateway);
    }

    private static async Task VerifyNotificationContractAsync(
        INotificationGateway gateway,
        CancellationToken cancellationToken)
    {
        var successfulItem = CreateWorkItem("通知成功");
        var failedItem = CreateWorkItem("通知 [notify-fail]");

        Assert.True(await gateway.SendOverdueAsync(successfulItem, cancellationToken));
        Assert.True(await gateway.SendEscalationAsync(successfulItem, cancellationToken));
        Assert.False(await gateway.SendOverdueAsync(failedItem, cancellationToken));
        Assert.False(await gateway.SendEscalationAsync(failedItem, cancellationToken));

        using var cancellationSource = new CancellationTokenSource();
        await cancellationSource.CancelAsync();

        var overdueException = await Assert.ThrowsAsync<OperationCanceledException>(
            () => gateway.SendOverdueAsync(successfulItem, cancellationSource.Token));
        var escalationException = await Assert.ThrowsAsync<OperationCanceledException>(
            () => gateway.SendEscalationAsync(successfulItem, cancellationSource.Token));

        Assert.Equal(cancellationSource.Token, overdueException.CancellationToken);
        Assert.Equal(cancellationSource.Token, escalationException.CancellationToken);
    }

    private static IOptions<DemoNotificationOptions> CreateOptions() =>
        Options.Create(new DemoNotificationOptions());

    private static WorkItem CreateWorkItem(string title) =>
        new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Priority = "Normal",
            DueAtUtc = DateTimeOffset.UnixEpoch,
            CreatedAtUtc = DateTimeOffset.UnixEpoch
        };
}

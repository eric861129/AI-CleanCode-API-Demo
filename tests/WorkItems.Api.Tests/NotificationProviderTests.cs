using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkItems.Api.Models;
using WorkItems.Api.Notifications;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationProviderTests
{
    [Fact]
    public async Task Providers_ReturnSuccessForRegularAndEscalationNotifications()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workItem = CreateWorkItem("通知成功");

        foreach (var provider in CreateProviders())
        {
            Assert.True(await provider.SendOverdueAsync(workItem, cancellationToken));
            Assert.True(await provider.SendEscalationAsync(workItem, cancellationToken));
        }
    }

    [Fact]
    public async Task Providers_ReturnFailureWhenTitleContainsExistingFailureMarker()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workItem = CreateWorkItem("驗證 [notify-fail] 標記");

        foreach (var provider in CreateProviders())
        {
            Assert.False(await provider.SendOverdueAsync(workItem, cancellationToken));
            Assert.False(await provider.SendEscalationAsync(workItem, cancellationToken));
        }
    }

    [Fact]
    public async Task Providers_PropagateAnAlreadyCanceledToken()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var workItem = CreateWorkItem("通知取消");

        foreach (var provider in CreateProviders())
        {
            var regularException = await Assert.ThrowsAsync<OperationCanceledException>(
                () => provider.SendOverdueAsync(workItem, cancellation.Token));
            var escalationException = await Assert.ThrowsAsync<OperationCanceledException>(
                () => provider.SendEscalationAsync(workItem, cancellation.Token));

            Assert.Equal(cancellation.Token, regularException.CancellationToken);
            Assert.Equal(cancellation.Token, escalationException.CancellationToken);
        }
    }

    [Fact]
    public void CompositionRoot_UsesDemoProviderWhenProviderIsNotConfigured()
    {
        using var factory = new WorkItemsApiFactory(useConfiguredNotificationGateway: true);
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();

        var gateway = scope.ServiceProvider.GetRequiredService<INotificationGateway>();

        Assert.IsType<DemoNotificationGateway>(gateway);
    }

    [Fact]
    public void CompositionRoot_UsesQueuedProviderWhenConfigured()
    {
        using var factory = new WorkItemsApiFactory(
            notificationProvider: "Queued",
            useConfiguredNotificationGateway: true);
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();

        var gateway = scope.ServiceProvider.GetRequiredService<INotificationGateway>();

        Assert.IsType<QueuedNotificationGateway>(gateway);
    }

    private static INotificationGateway[] CreateProviders()
    {
        var options = Options.Create(new DemoNotificationOptions());
        return
        [
            new DemoNotificationGateway(options),
            new QueuedNotificationGateway(options)
        ];
    }

    private static WorkItem CreateWorkItem(string title) =>
        new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Priority = "Normal",
            DueAtUtc = DateTimeOffset.UtcNow,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
}

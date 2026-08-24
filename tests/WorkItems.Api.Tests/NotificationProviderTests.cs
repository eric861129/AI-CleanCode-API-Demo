using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkItems.Api.Models;
using WorkItems.Api.Notifications;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationProviderTests
{
    [Fact]
    public void CompositionRoot_WhenProviderIsNotConfigured_UsesDemoProvider()
    {
        using var factory = new WorkItemsApiFactory(useRecordingNotificationGateway: false);
        using var scope = factory.Services.CreateScope();

        var gateway = scope.ServiceProvider.GetRequiredService<INotificationGateway>();

        Assert.IsType<DemoNotificationGateway>(gateway);
    }

    [Fact]
    public void CompositionRoot_WhenQueuedIsConfigured_UsesQueuedProvider()
    {
        using var factory = new WorkItemsApiFactory(
            notificationProvider: "Queued",
            useRecordingNotificationGateway: false);
        using var scope = factory.Services.CreateScope();

        var gateway = scope.ServiceProvider.GetRequiredService<INotificationGateway>();

        Assert.IsType<QueuedNotificationGateway>(gateway);
    }

    [Fact]
    public async Task DemoProvider_SupportsBothNotificationKindsFailureMarkerAndCancellation()
    {
        var provider = new DemoNotificationGateway(
            Options.Create(new DemoNotificationOptions()));

        await AssertProviderContractAsync(provider);
    }

    [Fact]
    public async Task QueuedProvider_SupportsBothNotificationKindsFailureMarkerAndCancellation()
    {
        var provider = new QueuedNotificationGateway();

        await AssertProviderContractAsync(provider);
    }

    private static async Task AssertProviderContractAsync(INotificationGateway provider)
    {
        var successfulItem = CreateWorkItem("決定性通知成功");
        var failedItem = CreateWorkItem("決定性通知 [notify-fail]");

        Assert.True(await provider.SendOverdueAsync(successfulItem, CancellationToken.None));
        Assert.True(await provider.SendEscalationAsync(successfulItem, CancellationToken.None));
        Assert.False(await provider.SendOverdueAsync(failedItem, CancellationToken.None));
        Assert.False(await provider.SendEscalationAsync(failedItem, CancellationToken.None));

        using var cancellationSource = new CancellationTokenSource();
        await cancellationSource.CancelAsync();
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => provider.SendOverdueAsync(successfulItem, cancellationSource.Token));
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => provider.SendEscalationAsync(successfulItem, cancellationSource.Token));
    }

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

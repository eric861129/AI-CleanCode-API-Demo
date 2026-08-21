using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkItems.Api.Models;
using WorkItems.Api.Notifications;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationProviderTests
{
    [Fact]
    public async Task DemoProvider_FulfillsBothNotificationRoles()
    {
        var provider = new DemoNotificationGateway(
            Options.Create(new DemoNotificationOptions()));

        await AssertNotificationRolesAsync(provider);
    }

    [Fact]
    public async Task QueuedProvider_FulfillsBothNotificationRoles()
    {
        var provider = new QueuedNotificationGateway();

        await AssertNotificationRolesAsync(provider);
    }

    [Theory]
    [InlineData(null, typeof(DemoNotificationGateway))]
    [InlineData("Demo", typeof(DemoNotificationGateway))]
    [InlineData("Queued", typeof(QueuedNotificationGateway))]
    public void CompositionRoot_ResolvesConfiguredNotificationProvider(
        string? configuredProvider,
        Type expectedProviderType)
    {
        using var factory = new NotificationProviderFactory(configuredProvider);
        using var scope = factory.Services.CreateScope();

        var provider = scope.ServiceProvider.GetRequiredService<INotificationGateway>();

        Assert.Equal(expectedProviderType, provider.GetType());
    }

    private static async Task AssertNotificationRolesAsync(INotificationGateway provider)
    {
        IOverdueNotificationGateway overdueNotifications = provider;
        IEscalationNotificationGateway escalationNotifications = provider;
        var successfulWorkItem = CreateWorkItem("一般標題");
        var failedWorkItem = CreateWorkItem("包含 [notify-fail] 標記");

        Assert.True(await overdueNotifications.SendOverdueAsync(
            successfulWorkItem,
            TestContext.Current.CancellationToken));
        Assert.False(await overdueNotifications.SendOverdueAsync(
            failedWorkItem,
            TestContext.Current.CancellationToken));
        Assert.True(await escalationNotifications.SendEscalationAsync(
            successfulWorkItem,
            TestContext.Current.CancellationToken));
        Assert.False(await escalationNotifications.SendEscalationAsync(
            failedWorkItem,
            TestContext.Current.CancellationToken));

        using var cancellationSource = new CancellationTokenSource();
        await cancellationSource.CancelAsync();

        var overdueCancellation = await Assert.ThrowsAsync<OperationCanceledException>(
            () => overdueNotifications.SendOverdueAsync(
                successfulWorkItem,
                cancellationSource.Token));
        var escalationCancellation = await Assert.ThrowsAsync<OperationCanceledException>(
            () => escalationNotifications.SendEscalationAsync(
                successfulWorkItem,
                cancellationSource.Token));

        Assert.Equal(cancellationSource.Token, overdueCancellation.CancellationToken);
        Assert.Equal(cancellationSource.Token, escalationCancellation.CancellationToken);
    }

    private static WorkItem CreateWorkItem(string title) =>
        new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Priority = "Normal",
            DueAtUtc = new DateTimeOffset(2026, 9, 1, 7, 0, 0, TimeSpan.Zero),
            CreatedAtUtc = new DateTimeOffset(2026, 8, 31, 7, 0, 0, TimeSpan.Zero)
        };

    private sealed class NotificationProviderFactory(string? provider)
        : WebApplicationFactory<Program>
    {
        private readonly string databasePath = Path.Combine(
            Path.GetTempPath(),
            $"ai-clean-code-notification-provider-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                var settings = new Dictionary<string, string?>
                {
                    ["ConnectionStrings:WorkItems"] =
                        $"Data Source={databasePath};Pooling=False"
                };

                if (provider is not null)
                {
                    settings["Notification:Provider"] = provider;
                }

                configuration.AddInMemoryCollection(settings);
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            if (disposing && File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }
}

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkItems.Api.Models;
using WorkItems.Api.Notifications;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationGatewayTests
{
    [Theory]
    [InlineData("Demo", false)]
    [InlineData("Demo", true)]
    [InlineData("Queued", false)]
    [InlineData("Queued", true)]
    public async Task Provider_WhenTitleHasNoFailureMarker_ReturnsSuccess(
        string providerName,
        bool sendEscalation)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var gateway = CreateGateway(providerName);
        var workItem = new WorkItem { Title = "決定性通知成功" };

        var succeeded = await SendAsync(
            gateway,
            workItem,
            sendEscalation,
            cancellationToken);

        Assert.True(succeeded);
    }

    [Theory]
    [InlineData("Demo", false)]
    [InlineData("Demo", true)]
    [InlineData("Queued", false)]
    [InlineData("Queued", true)]
    public async Task Provider_WhenTitleContainsFailureMarker_ReturnsFailure(
        string providerName,
        bool sendEscalation)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var gateway = CreateGateway(providerName);
        var workItem = new WorkItem { Title = "決定性通知 [notify-fail]" };

        var succeeded = await SendAsync(
            gateway,
            workItem,
            sendEscalation,
            cancellationToken);

        Assert.False(succeeded);
    }

    [Theory]
    [InlineData("Demo", false)]
    [InlineData("Demo", true)]
    [InlineData("Queued", false)]
    [InlineData("Queued", true)]
    public async Task Provider_WhenCancellationRequested_PropagatesCancellation(
        string providerName,
        bool sendEscalation)
    {
        using var cancellationSource = new CancellationTokenSource();
        await cancellationSource.CancelAsync();
        var gateway = CreateGateway(providerName);
        var workItem = new WorkItem { Title = "取消通知" };

        var exception = await Assert.ThrowsAsync<OperationCanceledException>(
            () => SendAsync(
                gateway,
                workItem,
                sendEscalation,
                cancellationSource.Token));

        Assert.Equal(cancellationSource.Token, exception.CancellationToken);
    }

    private static INotificationGateway CreateGateway(string providerName)
    {
        var options = Options.Create(new NotificationBehaviorOptions());

        return providerName switch
        {
            NotificationOptions.DemoProvider => new DemoNotificationGateway(options),
            NotificationOptions.QueuedProvider => new QueuedNotificationGateway(options),
            _ => throw new ArgumentOutOfRangeException(nameof(providerName), providerName, null)
        };
    }

    private static Task<bool> SendAsync(
        INotificationGateway gateway,
        WorkItem workItem,
        bool sendEscalation,
        CancellationToken cancellationToken) =>
        sendEscalation
            ? gateway.SendEscalationAsync(workItem, cancellationToken)
            : gateway.SendOverdueAsync(workItem, cancellationToken);
}

public sealed class NotificationProviderSelectionTests
{
    [Theory]
    [InlineData(null, typeof(DemoNotificationGateway))]
    [InlineData("Demo", typeof(DemoNotificationGateway))]
    [InlineData("Queued", typeof(QueuedNotificationGateway))]
    public void CompositionRoot_ResolvesConfiguredNotificationProvider(
        string? providerName,
        Type expectedProviderType)
    {
        using var factory = new NotificationProviderApiFactory(providerName);

        var gateway = factory.Services.GetRequiredService<INotificationGateway>();

        Assert.IsType(expectedProviderType, gateway);
    }

    private sealed class NotificationProviderApiFactory(string? providerName)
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

                if (providerName is not null)
                {
                    settings["Notification:Provider"] = providerName;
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

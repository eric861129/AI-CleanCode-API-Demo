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
    public async Task CompositionRoot_WhenQueuedIsConfigured_ResolvesQueuedProvider()
    {
        using var factory = new NotificationProviderApiFactory("Queued");
        await using var scope = factory.Services.CreateAsyncScope();

        var provider = scope.ServiceProvider.GetRequiredService<INotificationGateway>();

        Assert.IsType<QueuedNotificationGateway>(provider);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Demo")]
    public async Task CompositionRoot_WhenProviderIsNotQueued_ResolvesDemoProvider(
        string? configuredProvider)
    {
        using var factory = new NotificationProviderApiFactory(configuredProvider);
        await using var scope = factory.Services.CreateAsyncScope();

        var provider = scope.ServiceProvider.GetRequiredService<INotificationGateway>();

        Assert.IsType<DemoNotificationGateway>(provider);
    }

    [Theory]
    [InlineData("Demo", false)]
    [InlineData("Demo", true)]
    [InlineData("Queued", false)]
    [InlineData("Queued", true)]
    public async Task NotificationProvider_WhenTitleIsRegular_ReturnsSuccess(
        string providerName,
        bool useEscalationNotification)
    {
        var provider = CreateProvider(providerName);
        var workItem = new WorkItem { Title = "正常通知" };

        var succeeded = useEscalationNotification
            ? await provider.SendEscalationAsync(workItem, TestContext.Current.CancellationToken)
            : await provider.SendOverdueAsync(workItem, TestContext.Current.CancellationToken);

        Assert.True(succeeded);
    }

    [Theory]
    [InlineData("Demo", false)]
    [InlineData("Demo", true)]
    [InlineData("Queued", false)]
    [InlineData("Queued", true)]
    public async Task NotificationProvider_WhenTitleContainsFailureMarker_ReturnsFailure(
        string providerName,
        bool useEscalationNotification)
    {
        var provider = CreateProvider(providerName);
        var workItem = new WorkItem { Title = "排程失敗 [notify-fail]" };

        var succeeded = useEscalationNotification
            ? await provider.SendEscalationAsync(workItem, TestContext.Current.CancellationToken)
            : await provider.SendOverdueAsync(workItem, TestContext.Current.CancellationToken);

        Assert.False(succeeded);
    }

    [Theory]
    [InlineData("Demo", false)]
    [InlineData("Demo", true)]
    [InlineData("Queued", false)]
    [InlineData("Queued", true)]
    public async Task NotificationProvider_WhenCancellationIsRequested_PropagatesCancellation(
        string providerName,
        bool useEscalationNotification)
    {
        var provider = CreateProvider(providerName);
        var workItem = new WorkItem { Title = "取消通知" };
        using var cancellationSource = new CancellationTokenSource();
        await cancellationSource.CancelAsync();

        var exception = await Assert.ThrowsAsync<OperationCanceledException>(() =>
            useEscalationNotification
                ? provider.SendEscalationAsync(workItem, cancellationSource.Token)
                : provider.SendOverdueAsync(workItem, cancellationSource.Token));

        Assert.Equal(cancellationSource.Token, exception.CancellationToken);
    }

    private static INotificationGateway CreateProvider(string providerName)
    {
        var options = Options.Create(new NotificationOptions());
        return providerName switch
        {
            "Demo" => new DemoNotificationGateway(options),
            "Queued" => new QueuedNotificationGateway(options),
            _ => throw new ArgumentOutOfRangeException(
                nameof(providerName),
                providerName,
                "未知的測試通知 Provider。")
        };
    }

    private sealed class NotificationProviderApiFactory(string? provider)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                var settings = new Dictionary<string, string?>
                {
                    ["ConnectionStrings:WorkItems"] = "Data Source=:memory:"
                };
                if (provider is not null)
                {
                    settings["Notification:Provider"] = provider;
                }

                configuration.AddInMemoryCollection(settings);
            });
        }
    }
}

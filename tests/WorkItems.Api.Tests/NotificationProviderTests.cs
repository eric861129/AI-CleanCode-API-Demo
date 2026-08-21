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
    private static readonly DateTimeOffset CurrentUtc =
        new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(typeof(DemoNotificationGateway), false)]
    [InlineData(typeof(DemoNotificationGateway), true)]
    [InlineData(typeof(QueuedNotificationGateway), false)]
    [InlineData(typeof(QueuedNotificationGateway), true)]
    public async Task Provider_WhenTitleHasNoFailureMarker_ReturnsSuccess(
        Type providerType,
        bool sendEscalation)
    {
        var gateway = CreateGateway(providerType);
        var workItem = CreateWorkItem("一般逾期通知");

        var succeeded = await SendAsync(
            gateway,
            workItem,
            sendEscalation,
            TestContext.Current.CancellationToken);

        Assert.True(succeeded);
    }

    [Theory]
    [InlineData(typeof(DemoNotificationGateway), false)]
    [InlineData(typeof(DemoNotificationGateway), true)]
    [InlineData(typeof(QueuedNotificationGateway), false)]
    [InlineData(typeof(QueuedNotificationGateway), true)]
    public async Task Provider_WhenTitleContainsFailureMarker_ReturnsFailure(
        Type providerType,
        bool sendEscalation)
    {
        var gateway = CreateGateway(providerType);
        var workItem = CreateWorkItem("通知 [NoTiFy-FaIl] 情境");

        var succeeded = await SendAsync(
            gateway,
            workItem,
            sendEscalation,
            TestContext.Current.CancellationToken);

        Assert.False(succeeded);
    }

    [Theory]
    [InlineData(typeof(DemoNotificationGateway), false)]
    [InlineData(typeof(DemoNotificationGateway), true)]
    [InlineData(typeof(QueuedNotificationGateway), false)]
    [InlineData(typeof(QueuedNotificationGateway), true)]
    public async Task Provider_WhenCancellationIsRequested_PropagatesCancellation(
        Type providerType,
        bool sendEscalation)
    {
        var gateway = CreateGateway(providerType);
        var workItem = CreateWorkItem("取消通知");
        using var cancellationSource = new CancellationTokenSource();
        await cancellationSource.CancelAsync();

        var exception = await Assert.ThrowsAsync<OperationCanceledException>(
            () => SendAsync(
                gateway,
                workItem,
                sendEscalation,
                cancellationSource.Token));

        Assert.Equal(cancellationSource.Token, exception.CancellationToken);
    }

    [Fact]
    public async Task CompositionRoot_WhenProviderIsNotConfigured_ResolvesDemoProvider()
    {
        using var factory = new NotificationProviderApiFactory(provider: null);

        await using var scope = factory.Services.CreateAsyncScope();
        var gateway = scope.ServiceProvider.GetRequiredService<INotificationGateway>();

        Assert.IsType<DemoNotificationGateway>(gateway);
    }

    [Fact]
    public async Task CompositionRoot_WhenProviderIsDemo_ResolvesDemoProvider()
    {
        using var factory = new NotificationProviderApiFactory(provider: "Demo");

        await using var scope = factory.Services.CreateAsyncScope();
        var gateway = scope.ServiceProvider.GetRequiredService<INotificationGateway>();

        Assert.IsType<DemoNotificationGateway>(gateway);
    }

    [Fact]
    public async Task CompositionRoot_WhenProviderIsQueued_ResolvesQueuedProvider()
    {
        using var factory = new NotificationProviderApiFactory(provider: "Queued");

        await using var scope = factory.Services.CreateAsyncScope();
        var gateway = scope.ServiceProvider.GetRequiredService<INotificationGateway>();

        Assert.IsType<QueuedNotificationGateway>(gateway);
    }

    private static INotificationGateway CreateGateway(Type providerType)
    {
        var options = Options.Create(new DeterministicNotificationOptions());

        if (providerType == typeof(DemoNotificationGateway))
        {
            return new DemoNotificationGateway(options);
        }

        if (providerType == typeof(QueuedNotificationGateway))
        {
            return new QueuedNotificationGateway(options);
        }

        throw new ArgumentOutOfRangeException(
            nameof(providerType),
            providerType,
            "未知的通知 Provider 型別。");
    }

    private static Task<bool> SendAsync(
        INotificationGateway gateway,
        WorkItem workItem,
        bool sendEscalation,
        CancellationToken cancellationToken) =>
        sendEscalation
            ? gateway.SendEscalationAsync(workItem, cancellationToken)
            : gateway.SendOverdueAsync(workItem, cancellationToken);

    private static WorkItem CreateWorkItem(string title) =>
        new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Priority = "Normal",
            DueAtUtc = CurrentUtc.AddHours(-1),
            CreatedAtUtc = CurrentUtc.AddDays(-1)
        };

    private sealed class NotificationProviderApiFactory(string? provider)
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

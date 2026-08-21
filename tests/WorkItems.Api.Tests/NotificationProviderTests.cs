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
    [Theory]
    [InlineData("Demo")]
    [InlineData("Queued")]
    public async Task Provider_FulfillsOverdueNotificationContract(string providerName)
    {
        var gateway = CreateProvider(providerName);
        IOverdueNotificationGateway overdueNotifications = gateway;

        Assert.True(await overdueNotifications.SendOverdueAsync(
            CreateWorkItem("一般逾期通知成功"),
            TestContext.Current.CancellationToken));
        Assert.False(await overdueNotifications.SendOverdueAsync(
            CreateWorkItem("一般逾期通知失敗 [notify-fail]"),
            TestContext.Current.CancellationToken));

        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var exception = await Assert.ThrowsAsync<OperationCanceledException>(
            async () => await overdueNotifications.SendOverdueAsync(
                CreateWorkItem("一般逾期通知取消"),
                cancellation.Token));
        Assert.Equal(cancellation.Token, exception.CancellationToken);
    }

    [Theory]
    [InlineData("Demo")]
    [InlineData("Queued")]
    public async Task Provider_FulfillsEscalationNotificationContract(string providerName)
    {
        var gateway = CreateProvider(providerName);
        IEscalationNotificationGateway escalationNotifications = gateway;

        Assert.True(await escalationNotifications.SendEscalationAsync(
            CreateWorkItem("升級通知成功"),
            TestContext.Current.CancellationToken));
        Assert.False(await escalationNotifications.SendEscalationAsync(
            CreateWorkItem("升級通知失敗 [notify-fail]"),
            TestContext.Current.CancellationToken));

        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var exception = await Assert.ThrowsAsync<OperationCanceledException>(
            async () => await escalationNotifications.SendEscalationAsync(
                CreateWorkItem("升級通知取消"),
                cancellation.Token));
        Assert.Equal(cancellation.Token, exception.CancellationToken);
    }

    [Theory]
    [InlineData(null, typeof(DemoNotificationGateway))]
    [InlineData("Demo", typeof(DemoNotificationGateway))]
    [InlineData("Queued", typeof(QueuedNotificationGateway))]
    public void CompositionRoot_ResolvesConfiguredProvider(
        string? providerName,
        Type expectedProviderType)
    {
        using var factory = new NotificationProviderApiFactory(providerName);
        using var scope = factory.Services.CreateScope();

        var gateway = scope.ServiceProvider.GetRequiredService<INotificationGateway>();

        Assert.IsType(expectedProviderType, gateway);
        Assert.Same(
            gateway,
            scope.ServiceProvider.GetRequiredService<IOverdueNotificationGateway>());
        Assert.Same(
            gateway,
            scope.ServiceProvider.GetRequiredService<IEscalationNotificationGateway>());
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
                "未知的測試通知供應商。")
        };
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

    private sealed class NotificationProviderApiFactory(string? providerName)
        : WebApplicationFactory<Program>
    {
        private readonly string databasePath = Path.Combine(
            Path.GetTempPath(),
            $"ai-clean-code-day-16-provider-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                var settings = new Dictionary<string, string?>
                {
                    ["ConnectionStrings:WorkItems"] =
                        $"Data Source={databasePath};Pooling=False",
                    ["Notification:Provider"] = providerName
                };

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

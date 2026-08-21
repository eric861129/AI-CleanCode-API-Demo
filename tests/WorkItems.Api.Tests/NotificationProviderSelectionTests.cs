using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Notifications;
using WorkItems.Api.Ports;
using Xunit;

namespace WorkItems.Api.Tests;

/// <summary>
/// 驗證 Composition Root 依設定選用通知供應端。
/// </summary>
public sealed class NotificationProviderSelectionTests
{
    [Theory]
    [InlineData(null, typeof(DemoNotificationGateway))]
    [InlineData("Demo", typeof(DemoNotificationGateway))]
    [InlineData("Queued", typeof(QueuedNotificationGateway))]
    public void CompositionRoot_NotificationProvider_ResolvesExpectedAdapter(
        string? configuredProvider,
        Type expectedAdapterType)
    {
        using var factory = new NotificationProviderSelectionFactory(configuredProvider);
        using var scope = factory.Services.CreateScope();

        var notificationPort = scope.ServiceProvider
            .GetRequiredService<IOverdueNotificationPort>();

        Assert.Equal(expectedAdapterType, notificationPort.GetType());
    }

    private sealed class NotificationProviderSelectionFactory(string? configuredProvider)
        : WebApplicationFactory<Program>
    {
        private readonly string databasePath = Path.Combine(
            Path.GetTempPath(),
            $"ai-clean-code-provider-selection-{Guid.NewGuid():N}.db");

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
                if (configuredProvider is not null)
                {
                    settings["Notification:Provider"] = configuredProvider;
                }

                configuration.Sources.Clear();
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

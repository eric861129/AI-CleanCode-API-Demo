using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Notifications;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationProviderSelectionTests
{
    [Fact]
    public void CompositionRoot_ProviderIsDemo_ResolvesDemoGateway()
    {
        using var factory = new NotificationProviderFactory("Demo");
        using var scope = factory.Services.CreateScope();

        var gateway = scope.ServiceProvider.GetRequiredService<INotificationGateway>();

        Assert.IsType<DemoNotificationGateway>(gateway);
    }

    [Fact]
    public void CompositionRoot_ProviderIsQueued_ResolvesQueuedGateway()
    {
        using var factory = new NotificationProviderFactory("Queued");
        using var scope = factory.Services.CreateScope();

        var gateway = scope.ServiceProvider.GetRequiredService<INotificationGateway>();

        Assert.IsType<QueuedNotificationGateway>(gateway);
    }

    [Fact]
    public void CompositionRoot_ProviderIsNotConfigured_ResolvesDemoGateway()
    {
        using var factory = new NotificationProviderFactory(providerName: null);
        using var scope = factory.Services.CreateScope();

        var gateway = scope.ServiceProvider.GetRequiredService<INotificationGateway>();

        Assert.IsType<DemoNotificationGateway>(gateway);
    }

    private sealed class NotificationProviderFactory(string? providerName)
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

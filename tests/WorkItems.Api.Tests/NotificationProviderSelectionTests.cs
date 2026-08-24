using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Notifications.Contracts;
using WorkItems.Notifications.Plugins;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationProviderSelectionTests
{
    [Fact]
    public void CompositionRoot_WithoutProviderSetting_ResolvesDemoProvider()
    {
        using var factory = new NotificationProviderApiFactory(provider: null);

        var provider = ResolveNotificationProvider(factory);

        Assert.IsType<DemoNotificationProvider>(provider);
    }

    [Fact]
    public void CompositionRoot_WithDemoSetting_ResolvesDemoProvider()
    {
        using var factory = new NotificationProviderApiFactory(provider: "Demo");

        var provider = ResolveNotificationProvider(factory);

        Assert.IsType<DemoNotificationProvider>(provider);
    }

    [Fact]
    public void CompositionRoot_WithQueuedSetting_ResolvesQueuedProvider()
    {
        using var factory = new NotificationProviderApiFactory(provider: "Queued");

        var provider = ResolveNotificationProvider(factory);

        Assert.IsType<QueuedNotificationProvider>(provider);
    }

    private static INotificationDeliveryProvider ResolveNotificationProvider(
        NotificationProviderApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<INotificationDeliveryProvider>();
    }

    private sealed class NotificationProviderApiFactory(string? provider)
        : WebApplicationFactory<Program>
    {
        private readonly string databasePath = Path.Combine(
            Path.GetTempPath(),
            $"ai-clean-code-provider-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.Sources.Clear();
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

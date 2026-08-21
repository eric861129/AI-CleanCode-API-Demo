using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Notifications;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationProviderSelectionTests
{
    [Theory]
    [InlineData(null, typeof(DemoNotificationGateway))]
    [InlineData("Demo", typeof(DemoNotificationGateway))]
    [InlineData("Queued", typeof(QueuedNotificationGateway))]
    public void CompositionRoot_ProviderSetting_ResolvesExpectedCompleteProvider(
        string? configuredProvider,
        Type expectedProviderType)
    {
        using var factory = new ProviderSelectionApiFactory(configuredProvider);
        using var scope = factory.Services.CreateScope();

        var gateway = scope.ServiceProvider.GetRequiredService<INotificationGateway>();
        var overdueSender = scope.ServiceProvider.GetRequiredService<IOverdueNotificationSender>();
        var escalationSender = scope.ServiceProvider
            .GetRequiredService<IEscalationNotificationSender>();

        Assert.IsType(expectedProviderType, gateway);
        Assert.Same(gateway, overdueSender);
        Assert.Same(gateway, escalationSender);
    }

    private sealed class ProviderSelectionApiFactory(string? configuredProvider)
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

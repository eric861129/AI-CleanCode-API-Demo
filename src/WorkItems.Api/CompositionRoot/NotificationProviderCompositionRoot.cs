using Microsoft.Extensions.Options;
using WorkItems.Api.NotificationProviders;
using WorkItems.Api.NotificationProviders.Demo;
using WorkItems.Api.NotificationProviders.Queued;
using WorkItems.Api.UseCases.NotificationDelivery;

namespace WorkItems.Api.CompositionRoot;

/// <summary>
/// 集中設定通知供應商並將 Consumer Port 綁定至選定的 Provider。
/// </summary>
internal static class NotificationProviderCompositionRoot
{
    /// <summary>
    /// 註冊通知供應商設定、具體 Provider 與 Consumer Port 綁定。
    /// </summary>
    /// <param name="services">應用程式服務集合。</param>
    /// <returns>原服務集合。</returns>
    internal static IServiceCollection AddNotificationProviders(this IServiceCollection services)
    {
        services
            .AddOptions<NotificationOptions>()
            .BindConfiguration(NotificationOptions.SectionName)
            .Validate(
                options => options.Provider is "Demo" or "Queued",
                "通知供應商只支援 Demo 或 Queued。")
            .ValidateOnStart();
        services
            .AddOptions<DemoNotificationOptions>()
            .BindConfiguration(DemoNotificationOptions.SectionName)
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.FailureTitleMarker),
                "通知失敗標記不可為空白。")
            .ValidateOnStart();
        services
            .AddOptions<QueuedNotificationOptions>()
            .BindConfiguration(QueuedNotificationOptions.SectionName)
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.FailureTitleMarker),
                "通知失敗標記不可為空白。")
            .ValidateOnStart();
        services.AddScoped<DemoNotificationGateway>();
        services.AddScoped<QueuedNotificationGateway>();
        services.AddScoped<IWorkItemNotificationSender>(serviceProvider =>
        {
            var options = serviceProvider
                .GetRequiredService<IOptions<NotificationOptions>>()
                .Value;

            return options.Provider switch
            {
                "Demo" => serviceProvider.GetRequiredService<DemoNotificationGateway>(),
                "Queued" => serviceProvider.GetRequiredService<QueuedNotificationGateway>(),
                _ => throw new InvalidOperationException(
                    $"不支援的通知供應商設定：'{options.Provider}'。")
            };
        });

        return services;
    }
}

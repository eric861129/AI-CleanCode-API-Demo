using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace WorkItems.Notifications;

/// <summary>
/// 設定 Work Item 通知功能的相依性注入註冊。
/// </summary>
public static class NotificationServiceCollectionExtensions
{
    /// <summary>
    /// 加入設定選擇的 Work Item 通知 Provider。
    /// </summary>
    /// <param name="services">服務集合。</param>
    /// <param name="configuration">應用程式設定。</param>
    /// <returns>原服務集合。</returns>
    public static IServiceCollection AddWorkItemNotifications(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<NotificationOptions>()
            .Bind(configuration.GetSection(NotificationOptions.SectionName))
            .Validate(
                options => options.Provider is "Demo" or "Queued",
                "通知供應商只支援 Demo 或 Queued。")
            .ValidateOnStart();
        services
            .AddOptions<DemoNotificationOptions>()
            .Bind(configuration.GetSection(DemoNotificationOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.FailureTitleMarker),
                "通知失敗標記不可為空白。")
            .ValidateOnStart();
        services
            .AddOptions<QueuedNotificationOptions>()
            .Bind(configuration.GetSection(QueuedNotificationOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.FailureTitleMarker),
                "通知失敗標記不可為空白。")
            .ValidateOnStart();
        services.AddScoped<DemoNotificationGateway>();
        services.AddScoped<QueuedNotificationGateway>();
        services.AddScoped<IWorkItemNotificationSender>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<NotificationOptions>>().Value;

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

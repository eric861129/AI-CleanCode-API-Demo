using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace WorkItems.Persistence;

/// <summary>
/// 設定 Work Item 持久化功能的相依性注入註冊。
/// </summary>
public static class PersistenceServiceCollectionExtensions
{
    /// <summary>
    /// 加入使用 SQLite 的 Work Item 持久化功能。
    /// </summary>
    /// <param name="services">服務集合。</param>
    /// <param name="configuration">應用程式設定。</param>
    /// <returns>原服務集合。</returns>
    public static IServiceCollection AddWorkItemsPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<WorkItemsDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("WorkItems")));
        return services;
    }
}

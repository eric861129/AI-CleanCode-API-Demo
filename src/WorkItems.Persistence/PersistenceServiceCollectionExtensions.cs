using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace WorkItems.Api.Data;

/// <summary>
/// 提供 Work Item 持久化功能的相依性註冊。
/// </summary>
public static class PersistenceServiceCollectionExtensions
{
    /// <summary>
    /// 註冊使用 SQLite 的 Work Item 資料庫內容。
    /// </summary>
    /// <param name="services">服務集合。</param>
    /// <param name="configuration">提供 SQLite 連線字串的組態。</param>
    /// <returns>原服務集合。</returns>
    public static IServiceCollection AddWorkItemsPersistence(
        this IServiceCollection services,
        IConfiguration configuration) =>
        services.AddDbContext<WorkItemsDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("WorkItems")));
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Application.Data;
using WorkItems.Infrastructure.Data;

namespace WorkItems.Infrastructure;

/// <summary>
/// 提供 Work Item Infrastructure 的服務註冊。
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// 註冊 SQLite DbContext 與逾期處理所需的資料存取實作。
    /// </summary>
    /// <param name="services">服務集合。</param>
    /// <param name="configuration">包含 SQLite 連線字串的應用程式設定。</param>
    /// <returns>原服務集合。</returns>
    public static IServiceCollection AddWorkItemsPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<WorkItemsDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("WorkItems")));
        services.AddScoped<IOverdueWorkItemStore, EfOverdueWorkItemStore>();

        return services;
    }
}

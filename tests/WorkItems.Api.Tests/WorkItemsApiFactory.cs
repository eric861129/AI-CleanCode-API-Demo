using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WorkItems.Api.Models;
using WorkItems.Api.Notifications;

namespace WorkItems.Api.Tests;

/// <summary>
/// 建立使用獨立 SQLite 資料庫、固定時間與可觀察通知 Gateway 的測試主機。
/// </summary>
public sealed class WorkItemsApiFactory : WebApplicationFactory<Program>
{
    private static readonly DateTimeOffset DefaultUtcNow =
        new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);

    private readonly string databasePath = Path.Combine(
        Path.GetTempPath(),
        $"ai-clean-code-series-v2-{Guid.NewGuid():N}.db");

    private readonly FixedTimeProvider timeProvider;
    private readonly RecordingNotificationGateway notificationGateway;
    private readonly bool useConfiguredNotificationGateway;
    private readonly string? configuredNotificationProvider;

    /// <summary>
    /// 初始化測試主機。
    /// </summary>
    /// <param name="utcNow">測試期間固定的 UTC 時間。</param>
    /// <param name="notificationHandler">通知時要執行的可選測試行為。</param>
    /// <param name="useConfiguredNotificationGateway">是否保留 Composition Root 註冊的通知 Gateway。</param>
    /// <param name="configuredNotificationProvider">要提供給 Composition Root 的通知 Provider 名稱。</param>
    public WorkItemsApiFactory(
        DateTimeOffset? utcNow = null,
        Func<WorkItem, CancellationToken, Task<bool>>? notificationHandler = null,
        bool useConfiguredNotificationGateway = false,
        string? configuredNotificationProvider = null)
    {
        timeProvider = new FixedTimeProvider(utcNow ?? DefaultUtcNow);
        notificationGateway = new RecordingNotificationGateway(notificationHandler);
        this.useConfiguredNotificationGateway = useConfiguredNotificationGateway;
        this.configuredNotificationProvider = configuredNotificationProvider;
    }

    /// <summary>
    /// 取得測試使用的固定 UTC 時間。
    /// </summary>
    public DateTimeOffset UtcNow => timeProvider.GetUtcNow();

    /// <summary>
    /// 取得可查詢通知嘗試的測試 Gateway。
    /// </summary>
    public RecordingNotificationGateway Notifications => notificationGateway;

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["ConnectionStrings:WorkItems"] = $"Data Source={databasePath};Pooling=False"
            };

            if (configuredNotificationProvider is not null)
            {
                settings["Notification:Provider"] = configuredNotificationProvider;
            }

            configuration.AddInMemoryCollection(settings);
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(timeProvider);

            if (!useConfiguredNotificationGateway)
            {
                services.RemoveAll<INotificationGateway>();
                services.AddSingleton<INotificationGateway>(notificationGateway);
            }
        });
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && File.Exists(databasePath))
        {
            File.Delete(databasePath);
        }
    }
}

/// <summary>
/// 提供測試期間不會自行前進的時間來源。
/// </summary>
public sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => utcNow;
}

/// <summary>
/// 記錄通知嘗試，並允許測試指定成功、失敗或觀察行為。
/// </summary>
public sealed class RecordingNotificationGateway(
    Func<WorkItem, CancellationToken, Task<bool>>? notificationHandler = null)
    : INotificationGateway
{
    private readonly ConcurrentQueue<Guid> attemptedWorkItemIds = new();
    private readonly ConcurrentQueue<Guid> overdueWorkItemIds = new();
    private readonly ConcurrentQueue<Guid> escalatedWorkItemIds = new();
    private readonly Func<WorkItem, CancellationToken, Task<bool>> handler =
        notificationHandler ?? ((_, _) => Task.FromResult(true));

    /// <summary>
    /// 取得依發生順序記錄的工作項目識別碼。
    /// </summary>
    public IReadOnlyList<Guid> AttemptedWorkItemIds => attemptedWorkItemIds.ToArray();

    /// <summary>
    /// 取得依發生順序記錄的一般逾期通知工作項目識別碼。
    /// </summary>
    public IReadOnlyList<Guid> OverdueWorkItemIds => overdueWorkItemIds.ToArray();

    /// <summary>
    /// 取得依發生順序記錄的升級通知工作項目識別碼。
    /// </summary>
    public IReadOnlyList<Guid> EscalatedWorkItemIds => escalatedWorkItemIds.ToArray();

    /// <inheritdoc />
    public async Task<bool> SendOverdueAsync(
        WorkItem workItem,
        CancellationToken cancellationToken)
    {
        attemptedWorkItemIds.Enqueue(workItem.Id);
        overdueWorkItemIds.Enqueue(workItem.Id);
        return await handler(workItem, cancellationToken);
    }

    /// <summary>
    /// 記錄一次升級通知嘗試，並執行測試指定的通知行為。
    /// </summary>
    /// <param name="workItem">要通知的工作項目。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>測試指定的通知結果。</returns>
    public async Task<bool> SendEscalationAsync(
        WorkItem workItem,
        CancellationToken cancellationToken)
    {
        attemptedWorkItemIds.Enqueue(workItem.Id);
        escalatedWorkItemIds.Enqueue(workItem.Id);
        return await handler(workItem, cancellationToken);
    }
}

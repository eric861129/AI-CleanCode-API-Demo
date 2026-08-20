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

    /// <summary>
    /// 初始化測試主機。
    /// </summary>
    /// <param name="utcNow">測試期間固定的 UTC 時間。</param>
    /// <param name="notificationHandler">通知時要執行的可選測試行為。</param>
    public WorkItemsApiFactory(
        DateTimeOffset? utcNow = null,
        Func<WorkItem, CancellationToken, Task<bool>>? notificationHandler = null)
    {
        timeProvider = new FixedTimeProvider(utcNow ?? DefaultUtcNow);
        notificationGateway = new RecordingNotificationGateway(notificationHandler);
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
            configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:WorkItems"] = $"Data Source={databasePath};Pooling=False"
                });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(timeProvider);

            services.RemoveAll<INotificationGateway>();
            services.AddSingleton<INotificationGateway>(notificationGateway);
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
    private readonly ConcurrentQueue<Guid> overdueAttemptedWorkItemIds = new();
    private readonly ConcurrentQueue<Guid> escalationAttemptedWorkItemIds = new();
    private readonly Func<WorkItem, CancellationToken, Task<bool>> handler =
        notificationHandler ?? ((_, _) => Task.FromResult(true));

    /// <summary>
    /// 取得依發生順序記錄的工作項目識別碼。
    /// </summary>
    public IReadOnlyList<Guid> AttemptedWorkItemIds => attemptedWorkItemIds.ToArray();

    /// <summary>
    /// 取得依發生順序記錄的一般逾期通知工作項目識別碼。
    /// </summary>
    public IReadOnlyList<Guid> OverdueAttemptedWorkItemIds =>
        overdueAttemptedWorkItemIds.ToArray();

    /// <summary>
    /// 取得依發生順序記錄的升級通知工作項目識別碼。
    /// </summary>
    public IReadOnlyList<Guid> EscalationAttemptedWorkItemIds =>
        escalationAttemptedWorkItemIds.ToArray();

    /// <inheritdoc />
    public async Task<bool> SendOverdueAsync(
        WorkItem workItem,
        CancellationToken cancellationToken)
        => await RecordAndSendAsync(
            workItem,
            overdueAttemptedWorkItemIds,
            cancellationToken);

    /// <inheritdoc />
    public async Task<bool> SendEscalationAsync(
        WorkItem workItem,
        CancellationToken cancellationToken)
        => await RecordAndSendAsync(
            workItem,
            escalationAttemptedWorkItemIds,
            cancellationToken);

    private async Task<bool> RecordAndSendAsync(
        WorkItem workItem,
        ConcurrentQueue<Guid> notificationKindAttemptedWorkItemIds,
        CancellationToken cancellationToken)
    {
        notificationKindAttemptedWorkItemIds.Enqueue(workItem.Id);
        attemptedWorkItemIds.Enqueue(workItem.Id);
        return await handler(workItem, cancellationToken);
    }
}

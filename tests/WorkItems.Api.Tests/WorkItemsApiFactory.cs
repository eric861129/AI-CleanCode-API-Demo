using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using WorkItems.NotificationContracts;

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
    private readonly IInterceptor? saveChangesInterceptor;

    /// <summary>
    /// 初始化測試主機。
    /// </summary>
    /// <param name="utcNow">測試期間固定的 UTC 時間。</param>
    /// <param name="notificationHandler">通知時要執行的可選測試行為。</param>
    /// <param name="idempotentNotificationHandler">可觀察冪等鍵的通知測試行為。</param>
    /// <param name="saveChangesInterceptor">測試期間套用的儲存攔截器。</param>
    public WorkItemsApiFactory(
        DateTimeOffset? utcNow = null,
        Func<WorkItemNotification, CancellationToken, Task<bool>>? notificationHandler = null,
        Func<WorkItemNotification, string, CancellationToken, Task<bool>>?
            idempotentNotificationHandler = null,
        IInterceptor? saveChangesInterceptor = null)
    {
        timeProvider = new FixedTimeProvider(utcNow ?? DefaultUtcNow);
        notificationGateway = new RecordingNotificationGateway(
            notificationHandler,
            idempotentNotificationHandler);
        this.saveChangesInterceptor = saveChangesInterceptor;
    }

    /// <summary>
    /// 取得測試使用的固定 UTC 時間。
    /// </summary>
    public DateTimeOffset UtcNow => timeProvider.GetUtcNow();

    /// <summary>
    /// 將測試用固定時間向前推進指定長度。
    /// </summary>
    /// <param name="duration">要前進的時間長度。</param>
    public void Advance(TimeSpan duration) => timeProvider.Advance(duration);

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

            services.RemoveAll<IWorkItemNotificationSender>();
            services.AddSingleton<IWorkItemNotificationSender>(notificationGateway);

            if (saveChangesInterceptor is not null)
            {
                services.AddDbContext<WorkItemsDbContext>(
                    options => options.AddInterceptors(saveChangesInterceptor));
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
public sealed class FixedTimeProvider : TimeProvider
{
    private long utcNowUnixTimeMilliseconds;

    /// <summary>
    /// 初始化可由測試控制的 UTC 時間來源。
    /// </summary>
    /// <param name="utcNow">初始 UTC 時間。</param>
    public FixedTimeProvider(DateTimeOffset utcNow)
    {
        utcNowUnixTimeMilliseconds = utcNow.ToUnixTimeMilliseconds();
    }

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() =>
        DateTimeOffset.FromUnixTimeMilliseconds(
            Interlocked.Read(ref utcNowUnixTimeMilliseconds));

    /// <summary>
    /// 將目前 UTC 時間向前推進指定長度。
    /// </summary>
    /// <param name="duration">要前進的時間長度。</param>
    public void Advance(TimeSpan duration)
    {
        if (duration < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(duration),
                duration,
                "測試時間只能向前推進。");
        }

        Interlocked.Add(ref utcNowUnixTimeMilliseconds, (long)duration.TotalMilliseconds);
    }
}

/// <summary>
/// 記錄通知嘗試，並允許測試指定成功、失敗或觀察行為。
/// </summary>
public sealed class RecordingNotificationGateway(
    Func<WorkItemNotification, CancellationToken, Task<bool>>? notificationHandler = null,
    Func<WorkItemNotification, string, CancellationToken, Task<bool>>?
        idempotentNotificationHandler = null)
    : IWorkItemNotificationSender
{
    private readonly ConcurrentQueue<Guid> attemptedWorkItemIds = new();
    private readonly ConcurrentQueue<Guid> overdueWorkItemIds = new();
    private readonly ConcurrentQueue<Guid> escalatedWorkItemIds = new();
    private readonly ConcurrentQueue<string> attemptedIdempotencyKeys = new();
    private readonly Func<WorkItemNotification, string, CancellationToken, Task<bool>> handler =
        idempotentNotificationHandler ??
        (notificationHandler is null
            ? ((_, _, _) => Task.FromResult(true))
            : ((workItem, _, cancellationToken) =>
                notificationHandler(workItem, cancellationToken)));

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

    /// <summary>
    /// 取得依發生順序記錄的通知冪等鍵。
    /// </summary>
    public IReadOnlyList<string> AttemptedIdempotencyKeys =>
        attemptedIdempotencyKeys.ToArray();

    /// <inheritdoc />
    public async Task<bool> SendOverdueAsync(
        WorkItemNotification notification,
        CancellationToken cancellationToken)
    {
        var workItemId = ReadWorkItemId(notification.IdempotencyKey);
        attemptedWorkItemIds.Enqueue(workItemId);
        overdueWorkItemIds.Enqueue(workItemId);
        attemptedIdempotencyKeys.Enqueue(notification.IdempotencyKey);
        return await handler(
            notification,
            notification.IdempotencyKey,
            cancellationToken);
    }

    /// <summary>
    /// 記錄一次升級通知嘗試，並執行測試指定的通知行為。
    /// </summary>
    /// <param name="notification">Provider 傳送通知所需的資料。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>測試指定的通知結果。</returns>
    public async Task<bool> SendEscalationAsync(
        WorkItemNotification notification,
        CancellationToken cancellationToken)
    {
        var workItemId = ReadWorkItemId(notification.IdempotencyKey);
        attemptedWorkItemIds.Enqueue(workItemId);
        escalatedWorkItemIds.Enqueue(workItemId);
        attemptedIdempotencyKeys.Enqueue(notification.IdempotencyKey);
        return await handler(
            notification,
            notification.IdempotencyKey,
            cancellationToken);
    }

    private static Guid ReadWorkItemId(string idempotencyKey)
    {
        const string prefix = "work-item:";
        const string suffix = ":status:";
        var idEndIndex = idempotencyKey.IndexOf(suffix, StringComparison.Ordinal);
        return Guid.Parse(idempotencyKey.AsSpan(prefix.Length, idEndIndex - prefix.Length));
    }
}

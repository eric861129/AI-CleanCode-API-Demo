using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class OverdueProcessingWorkerTests
{
    [Fact]
    public void Host_WhenEnabledWithZeroInterval_RejectsConfiguration()
    {
        using var factory = new WorkItemsApiFactory();
        using var configuredFactory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["OverdueProcessing:Enabled"] = "true",
                        ["OverdueProcessing:IntervalSeconds"] = "0"
                    })));

        var exception = Assert.Throws<OptionsValidationException>(
            () => configuredFactory.CreateClient());

        Assert.Contains(
            "啟用排程逾期處理時，執行間隔秒數必須大於 0。",
            exception.Failures);
    }

    [Fact]
    public async Task Host_WithDefaultOptions_RegistersDisabledWorkerWithoutProcessingDueItems()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var dueWorkItem = CreateDueWorkItem(factory.UtcNow);
        await SeedAsync(factory, dueWorkItem, cancellationToken);
        var options = factory.Services
            .GetRequiredService<IOptions<OverdueProcessingOptions>>()
            .Value;
        var worker = factory.Services
            .GetServices<IHostedService>()
            .OfType<OverdueProcessingWorker>()
            .Single();

        Assert.NotNull(worker);
        Assert.False(options.Enabled);
        Assert.Equal(60, options.IntervalSeconds);
        Assert.Empty(factory.Notifications.AttemptedWorkItemIds);
    }

    [Fact]
    public async Task StartAsync_WhenEnabled_ImmediatelyProcessesDueItemsThroughExistingUseCase()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var notificationAttempted = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (_, _) =>
            {
                notificationAttempted.TrySetResult();
                return Task.FromResult(true);
            });
        var dueWorkItem = CreateDueWorkItem(factory.UtcNow);
        await SeedAsync(factory, dueWorkItem, cancellationToken);
        var worker = CreateWorker(
            factory,
            new OverdueProcessingOptions
            {
                Enabled = true,
                IntervalSeconds = 60
            });

        await worker.StartAsync(cancellationToken);
        await notificationAttempted.Task.WaitAsync(cancellationToken);
        await worker.StopAsync(cancellationToken);

        Assert.Equal([dueWorkItem.Id], factory.Notifications.AttemptedWorkItemIds);
    }

    [Fact]
    public async Task StopAsync_CancelsTheTokenPassedToTheExistingUseCase()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var receivedToken = new TaskCompletionSource<CancellationToken>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        using var factory = new WorkItemsApiFactory(
            notificationHandler: async (_, token) =>
            {
                receivedToken.TrySetResult(token);
                await Task.Delay(Timeout.InfiniteTimeSpan, token);
                return true;
            });
        var dueWorkItem = CreateDueWorkItem(factory.UtcNow);
        await SeedAsync(factory, dueWorkItem, cancellationToken);
        var worker = CreateWorker(
            factory,
            new OverdueProcessingOptions
            {
                Enabled = true,
                IntervalSeconds = 60
            });

        await worker.StartAsync(cancellationToken);
        var processingCancellationToken = await receivedToken.Task.WaitAsync(cancellationToken);
        await worker.StopAsync(cancellationToken);

        Assert.True(processingCancellationToken.IsCancellationRequested);
    }

    [Fact]
    public async Task StartAsync_WhenProcessingThrows_LogsTheFailure()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var processingException = new InvalidOperationException("通知供應端無法使用。");
        var logger = new RecordingWorkerLogger();
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (_, _) => Task.FromException<bool>(processingException));
        var dueWorkItem = CreateDueWorkItem(factory.UtcNow);
        await SeedAsync(factory, dueWorkItem, cancellationToken);
        var worker = CreateWorker(
            factory,
            new OverdueProcessingOptions
            {
                Enabled = true,
                IntervalSeconds = 60
            },
            logger);

        await worker.StartAsync(cancellationToken);
        var loggedFailure = await logger.ErrorLogged.WaitAsync(cancellationToken);
        await worker.StopAsync(cancellationToken);

        Assert.Same(processingException, loggedFailure.Exception);
        Assert.Equal("排程逾期處理執行失敗。", loggedFailure.Message);
    }

    private static OverdueProcessingWorker CreateWorker(
        WorkItemsApiFactory factory,
        OverdueProcessingOptions options,
        ILogger<OverdueProcessingWorker>? logger = null) =>
        new(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(options),
            logger ?? NullLogger<OverdueProcessingWorker>.Instance);

    private static WorkItem CreateDueWorkItem(DateTimeOffset currentUtc) =>
        new()
        {
            Id = Guid.NewGuid(),
            Title = "Worker 逾期項目",
            Priority = "Normal",
            DueAtUtc = currentUtc.AddMinutes(-1),
            CreatedAtUtc = currentUtc.AddDays(-1)
        };

    private static async Task SeedAsync(
        WorkItemsApiFactory factory,
        WorkItem workItem,
        CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        database.WorkItems.Add(workItem);
        await database.SaveChangesAsync(cancellationToken);
    }

    private sealed class RecordingWorkerLogger : ILogger<OverdueProcessingWorker>
    {
        private readonly TaskCompletionSource<LoggedFailure> errorLogged = new(
            TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<LoggedFailure> ErrorLogged => errorLogged.Task;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull =>
            null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Error && exception is not null)
            {
                errorLogged.TrySetResult(new LoggedFailure(exception, formatter(state, exception)));
            }
        }
    }

    private sealed record LoggedFailure(Exception Exception, string Message);
}

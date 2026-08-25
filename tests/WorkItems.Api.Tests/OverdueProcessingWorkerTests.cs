using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WorkItems.Api.UseCases.OverdueProcessing;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class OverdueProcessingWorkerTests
{
    [Fact]
    public async Task StopAsync_WhenUseCaseIsRunning_PropagatesHostStoppingCancellation()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var processor = new StoppingAwareOverdueWorkItemProcessor();
        await using var serviceProvider = CreateServiceProvider(processor);
        var worker = CreateWorker(
            serviceProvider,
            new OverdueProcessingOptions
            {
                Enabled = true,
                IntervalSeconds = 60
            });

        await worker.StartAsync(cancellationToken);
        await processor.Started.WaitAsync(cancellationToken);

        await worker.StopAsync(cancellationToken);
        var stoppingToken = await processor.CancellationObserved.WaitAsync(cancellationToken);

        Assert.True(stoppingToken.IsCancellationRequested);
    }

    [Fact]
    public async Task StartAsync_WhenEnabled_ImmediatelyCallsUseCaseAndPassesStoppingCancellation()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var processor = new RecordingOverdueWorkItemProcessor();
        await using var serviceProvider = CreateServiceProvider(processor);
        var worker = CreateWorker(
            serviceProvider,
            new OverdueProcessingOptions
            {
                Enabled = true,
                IntervalSeconds = 60
            });

        await worker.StartAsync(cancellationToken);
        var receivedCancellationToken = await processor.Invocation;

        await worker.StopAsync(cancellationToken);

        Assert.True(receivedCancellationToken.CanBeCanceled);
        Assert.True(receivedCancellationToken.IsCancellationRequested);
        Assert.Equal(1, processor.InvocationCount);
    }

    [Fact]
    public async Task StartAsync_WithDefaultOptions_DoesNotCallUseCase()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var processor = new RecordingOverdueWorkItemProcessor();
        await using var serviceProvider = CreateServiceProvider(processor);
        var defaultOptions = new OverdueProcessingOptions();
        var worker = CreateWorker(serviceProvider, defaultOptions);

        await worker.StartAsync(cancellationToken);
        await worker.StopAsync(cancellationToken);

        Assert.False(defaultOptions.Enabled);
        Assert.Equal(60, defaultOptions.IntervalSeconds);
        Assert.Equal(0, processor.InvocationCount);
    }

    private static ServiceProvider CreateServiceProvider(
        IOverdueWorkItemProcessor processor)
    {
        var services = new ServiceCollection();
        services.AddScoped<IOverdueWorkItemProcessor>(_ => processor);
        return services.BuildServiceProvider();
    }

    private static OverdueProcessingWorker CreateWorker(
        ServiceProvider serviceProvider,
        OverdueProcessingOptions options) =>
        new(
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(options),
            TimeProvider.System,
            NullLogger<OverdueProcessingWorker>.Instance);

    private sealed class RecordingOverdueWorkItemProcessor : IOverdueWorkItemProcessor
    {
        private readonly TaskCompletionSource<CancellationToken> invocation =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int invocationCount;

        public Task<CancellationToken> Invocation => invocation.Task;

        public int InvocationCount => invocationCount;

        public Task<OverdueProcessingSummary> ProcessAsync(
            CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref invocationCount);
            invocation.TrySetResult(cancellationToken);

            return Task.FromResult(new OverdueProcessingSummary(0, 0, 0, []));
        }
    }

    private sealed class StoppingAwareOverdueWorkItemProcessor : IOverdueWorkItemProcessor
    {
        private readonly TaskCompletionSource started = new(
            TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<CancellationToken> cancellationObserved = new(
            TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Started => started.Task;

        public Task<CancellationToken> CancellationObserved => cancellationObserved.Task;

        public async Task<OverdueProcessingSummary> ProcessAsync(
            CancellationToken cancellationToken)
        {
            started.TrySetResult();

            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                cancellationObserved.TrySetResult(cancellationToken);
                throw;
            }

            throw new InvalidOperationException("停止前不應結束等待。");
        }
    }
}

using Microsoft.Extensions.Options;
using WorkItems.Api.UseCases.OverdueProcessing;

namespace WorkItems.Api;

/// <summary>
/// 依設定間隔觸發逾期工作項目處理。
/// </summary>
public sealed class OverdueProcessingWorker(
    IServiceScopeFactory serviceScopeFactory,
    IOptions<OverdueProcessingOptions> options,
    TimeProvider timeProvider,
    ILogger<OverdueProcessingWorker> logger) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            return;
        }

        var interval = TimeSpan.FromSeconds(settings.IntervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = serviceScopeFactory.CreateAsyncScope();
                var processor = scope.ServiceProvider
                    .GetRequiredService<IOverdueWorkItemProcessor>();
                await processor.ProcessAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "排程逾期處理執行失敗，將於下一個間隔重試。");
            }

            await Task.Delay(interval, timeProvider, stoppingToken);
        }
    }
}

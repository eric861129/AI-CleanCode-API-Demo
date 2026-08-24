using Microsoft.Extensions.Options;

namespace WorkItems.Api;

/// <summary>
/// 定義排程逾期處理的執行設定。
/// </summary>
public sealed class OverdueProcessingOptions
{
    /// <summary>
    /// 取得設定區段名稱。
    /// </summary>
    public const string SectionName = "OverdueProcessing";

    /// <summary>
    /// 取得是否啟用排程逾期處理。
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// 取得相鄰兩次逾期處理之間的秒數。
    /// </summary>
    public int IntervalSeconds { get; init; } = 60;
}

/// <summary>
/// 依設定間隔執行逾期工作項目處理。
/// </summary>
public sealed class OverdueProcessingWorker(
    IServiceScopeFactory serviceScopeFactory,
    IOptions<OverdueProcessingOptions> options,
    ILogger<OverdueProcessingWorker> logger) : BackgroundService
{
    private readonly OverdueProcessingOptions processingOptions = options.Value;

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!processingOptions.Enabled)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = serviceScopeFactory.CreateAsyncScope();
                var overdueWorkItemProcessor = scope.ServiceProvider
                    .GetRequiredService<OverdueWorkItemProcessor>();
                await overdueWorkItemProcessor.ProcessAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "排程逾期處理執行失敗。");
            }

            await Task.Delay(
                TimeSpan.FromSeconds(processingOptions.IntervalSeconds),
                stoppingToken);
        }
    }
}

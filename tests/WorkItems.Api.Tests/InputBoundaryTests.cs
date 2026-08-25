using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Contracts;
using WorkItems.Api.Data;
using WorkItems.Api.UseCases.OverdueProcessing;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class InputBoundaryTests
{
    [Fact]
    public async Task Controller_ProcessOverdue_ExecutesSharedUseCasePort()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var summary = new OverdueProcessingSummary(
            2,
            3,
            1,
            [Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc")]);
        var processor = new RecordingOverdueWorkItemProcessor(summary);
        var controller = new WorkItemsController(
            scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>(),
            new FixedTimeProvider(factory.UtcNow),
            processor);

        var action = await controller.ProcessOverdue(cancellationToken);

        var result = Assert.IsType<OkObjectResult>(action.Result);
        var response = Assert.IsType<ProcessOverdueResponse>(result.Value);
        Assert.Equal(summary.ProcessedCount, response.ProcessedCount);
        Assert.Equal(summary.NotificationAttemptCount, response.NotificationAttemptCount);
        Assert.Equal(summary.NotificationFailureCount, response.NotificationFailureCount);
        Assert.Equal(
            summary.FailedNotificationWorkItemIds,
            response.FailedNotificationWorkItemIds);
        Assert.Equal(cancellationToken, processor.ReceivedCancellationToken);
    }

    private sealed class RecordingOverdueWorkItemProcessor(OverdueProcessingSummary summary)
        : IOverdueWorkItemProcessor
    {
        public CancellationToken ReceivedCancellationToken { get; private set; }

        public Task<OverdueProcessingSummary> ProcessAsync(
            CancellationToken cancellationToken)
        {
            ReceivedCancellationToken = cancellationToken;
            return Task.FromResult(summary);
        }
    }
}

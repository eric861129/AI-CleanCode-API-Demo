using WorkItems.Api.UseCases.NotificationDelivery;
using WorkItems.Api.UseCases.OverdueProcessing;
using WorkItems.Api.UseCases.WorkItemLifecycle;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class OverdueWorkItemProcessorBoundaryTests
{
    [Fact]
    public async Task ProcessAsync_WithTestAdapters_DoesNotRequirePersistenceTechnology()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var marker = new TestOverdueWorkItemMarker(processedCount: 2);
        var dispatcher = new TestNotificationOutboxDispatcher(
            new NotificationDispatchSummary(3, 1, [Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")]));
        var processor = new OverdueWorkItemProcessor(marker, dispatcher);

        var summary = await processor.ProcessAsync(cancellationToken);

        Assert.Equal(2, summary.ProcessedCount);
        Assert.Equal(3, summary.NotificationAttemptCount);
        Assert.Equal(1, summary.NotificationFailureCount);
        Assert.Equal(
            [Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")],
            summary.FailedNotificationWorkItemIds);
        Assert.Equal(cancellationToken, marker.ReceivedCancellationToken);
        Assert.Equal(cancellationToken, dispatcher.ReceivedCancellationToken);
    }

    private sealed class TestOverdueWorkItemMarker(int processedCount)
        : IOverdueWorkItemMarker
    {
        public CancellationToken ReceivedCancellationToken { get; private set; }

        public Task<int> MarkDueWorkItemsOverdueAndCreateNotificationOutboxesAsync(
            CancellationToken cancellationToken)
        {
            ReceivedCancellationToken = cancellationToken;
            return Task.FromResult(processedCount);
        }
    }

    private sealed class TestNotificationOutboxDispatcher(NotificationDispatchSummary summary)
        : INotificationOutboxDispatcher
    {
        public CancellationToken ReceivedCancellationToken { get; private set; }

        public Task<NotificationDispatchSummary> DispatchPendingAsync(
            CancellationToken cancellationToken)
        {
            ReceivedCancellationToken = cancellationToken;
            return Task.FromResult(summary);
        }
    }
}

using WorkItems.Api.UseCases.NotificationDelivery;
using WorkItems.Notifications.Contracts;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationDispatchPolicyTests
{
    private static readonly DateTimeOffset ClaimUtc =
        new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CalculateLeaseExpiration_ReturnsOneMinuteAfterClaimTime()
    {
        var policy = CreatePolicy();

        var leaseExpiration = policy.CalculateLeaseExpiration(ClaimUtc);

        Assert.Equal(ClaimUtc.AddMinutes(1), leaseExpiration);
    }

    [Theory]
    [InlineData("Escalation", NotificationDeliveryKind.Escalation)]
    [InlineData("Overdue", NotificationDeliveryKind.Overdue)]
    [InlineData("escalation", NotificationDeliveryKind.Overdue)]
    [InlineData("Unknown", NotificationDeliveryKind.Overdue)]
    public void SelectDeliveryRoute_PreservesExistingNotificationKindRouting(
        string notificationKind,
        NotificationDeliveryKind expectedRoute)
    {
        var policy = CreatePolicy();

        var route = policy.SelectDeliveryRoute(notificationKind);

        Assert.Equal(expectedRoute, route);
    }

    [Theory]
    [InlineData(true, NotificationDispatchCompletion.MarkSent)]
    [InlineData(false, NotificationDispatchCompletion.ScheduleRetry)]
    public void DecideCompletion_ReturnsActionForAcknowledgement(
        bool acknowledged,
        NotificationDispatchCompletion expectedCompletion)
    {
        var policy = CreatePolicy();

        var completion = policy.DecideCompletion(acknowledged);

        Assert.Equal(expectedCompletion, completion);
    }

    [Fact]
    public async Task DeliverAsync_MapsStoredIntentToStableDeliveryContract()
    {
        var provider = new RecordingDeliveryProvider();
        var policy = new NotificationDispatchPolicy(provider);
        var workItemId = Guid.NewGuid();

        var acknowledged = await policy.DeliverAsync(
            "Escalation",
            workItemId,
            "需要升級",
            "stable-key",
            TestContext.Current.CancellationToken);

        Assert.True(acknowledged);
        Assert.Equal(
            new NotificationDeliveryRequest(
                workItemId,
                "需要升級",
                NotificationDeliveryKind.Escalation,
                "stable-key"),
            provider.Delivery);
    }

    private static NotificationDispatchPolicy CreatePolicy() =>
        new(new RecordingDeliveryProvider());

    private sealed class RecordingDeliveryProvider : INotificationDeliveryProvider
    {
        public NotificationDeliveryRequest? Delivery { get; private set; }

        public Task<bool> DeliverAsync(
            NotificationDeliveryRequest delivery,
            CancellationToken cancellationToken)
        {
            Delivery = delivery;
            return Task.FromResult(true);
        }
    }
}

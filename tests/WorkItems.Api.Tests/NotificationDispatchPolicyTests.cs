using WorkItems.Api.UseCases.NotificationDelivery;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationDispatchPolicyTests
{
    private static readonly DateTimeOffset ClaimUtc =
        new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CalculateLeaseExpiration_ReturnsOneMinuteAfterClaimTime()
    {
        var policy = new NotificationDispatchPolicy();

        var leaseExpiration = policy.CalculateLeaseExpiration(ClaimUtc);

        Assert.Equal(ClaimUtc.AddMinutes(1), leaseExpiration);
    }

    [Theory]
    [InlineData("Escalation", NotificationDeliveryRoute.Escalation)]
    [InlineData("Overdue", NotificationDeliveryRoute.Overdue)]
    [InlineData("escalation", NotificationDeliveryRoute.Overdue)]
    [InlineData("Unknown", NotificationDeliveryRoute.Overdue)]
    public void SelectDeliveryRoute_PreservesExistingNotificationKindRouting(
        string notificationKind,
        NotificationDeliveryRoute expectedRoute)
    {
        var policy = new NotificationDispatchPolicy();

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
        var policy = new NotificationDispatchPolicy();

        var completion = policy.DecideCompletion(acknowledged);

        Assert.Equal(expectedCompletion, completion);
    }
}

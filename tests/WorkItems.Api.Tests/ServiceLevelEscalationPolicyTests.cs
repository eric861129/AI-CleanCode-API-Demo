using WorkItems.Api.Models;
using WorkItems.Api.Policies;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class ServiceLevelEscalationPolicyTests
{
    private static readonly DateTimeOffset CurrentUtc =
        new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("High", 24)]
    [InlineData("Normal", 72)]
    public void RequiresEscalationNotification_WhenThresholdIsReached_ReturnsTrue(
        string priority,
        int overdueHours)
    {
        var policy = new ServiceLevelEscalationPolicy();
        var workItem = CreateWorkItem(priority, CurrentUtc.AddHours(-overdueHours));

        var result = policy.RequiresEscalationNotification(workItem, CurrentUtc);

        Assert.True(result);
    }

    [Theory]
    [InlineData("High", 24)]
    [InlineData("Normal", 72)]
    public void RequiresEscalationNotification_OneMillisecondBeforeThreshold_ReturnsFalse(
        string priority,
        int thresholdHours)
    {
        var policy = new ServiceLevelEscalationPolicy();
        var workItem = CreateWorkItem(
            priority,
            CurrentUtc.AddHours(-thresholdHours).AddMilliseconds(1));

        var result = policy.RequiresEscalationNotification(workItem, CurrentUtc);

        Assert.False(result);
    }

    private static WorkItem CreateWorkItem(string priority, DateTimeOffset dueAtUtc) =>
        new()
        {
            Id = Guid.NewGuid(),
            Title = "服務等級政策測試",
            Priority = priority,
            DueAtUtc = dueAtUtc,
            CreatedAtUtc = dueAtUtc.AddDays(-1)
        };
}

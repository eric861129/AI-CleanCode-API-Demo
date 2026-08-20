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
    public void RequiresEscalation_AtServiceLevelThreshold_ReturnsTrue(
        string priority,
        int overdueHours)
    {
        var policy = new ServiceLevelEscalationPolicy();

        var requiresEscalation = policy.RequiresEscalation(
            priority,
            CurrentUtc.AddHours(-overdueHours),
            CurrentUtc);

        Assert.True(requiresEscalation);
    }

    [Theory]
    [InlineData("High", 24)]
    [InlineData("Normal", 72)]
    public void RequiresEscalation_OneMillisecondBeforeServiceLevelThreshold_ReturnsFalse(
        string priority,
        int overdueHours)
    {
        var policy = new ServiceLevelEscalationPolicy();

        var requiresEscalation = policy.RequiresEscalation(
            priority,
            CurrentUtc.AddHours(-overdueHours).AddMilliseconds(1),
            CurrentUtc);

        Assert.False(requiresEscalation);
    }
}

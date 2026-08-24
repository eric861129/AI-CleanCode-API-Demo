using WorkItems.ServiceLevel;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class ServiceLevelPolicyTests
{
    private static readonly DateTimeOffset CurrentUtc =
        new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void RequiresEscalation_HighPriorityAt24HourThreshold_ReturnsTrue()
    {
        var requiresEscalation = ServiceLevelEscalationPolicy.RequiresEscalation(
            "High",
            CurrentUtc.AddHours(-24),
            CurrentUtc);

        Assert.True(requiresEscalation);
    }

    [Fact]
    public void RequiresEscalation_HighPriorityBefore24HourThreshold_ReturnsFalse()
    {
        var requiresEscalation = ServiceLevelEscalationPolicy.RequiresEscalation(
            "High",
            CurrentUtc.AddHours(-24).AddMilliseconds(1),
            CurrentUtc);

        Assert.False(requiresEscalation);
    }

    [Fact]
    public void RequiresEscalation_NormalPriorityAt72HourThreshold_ReturnsTrue()
    {
        var requiresEscalation = ServiceLevelEscalationPolicy.RequiresEscalation(
            "Normal",
            CurrentUtc.AddHours(-72),
            CurrentUtc);

        Assert.True(requiresEscalation);
    }

    [Fact]
    public void RequiresEscalation_NormalPriorityBefore72HourThreshold_ReturnsFalse()
    {
        var requiresEscalation = ServiceLevelEscalationPolicy.RequiresEscalation(
            "Normal",
            CurrentUtc.AddHours(-72).AddMilliseconds(1),
            CurrentUtc);

        Assert.False(requiresEscalation);
    }
}

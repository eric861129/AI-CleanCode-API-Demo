using WorkItems.ServiceLevel;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class ServiceLevelEscalationRuleTests
{
    private static readonly DateTimeOffset CurrentUtc =
        new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("High", 24, true)]
    [InlineData("High", 23, false)]
    [InlineData("Normal", 72, true)]
    [InlineData("Normal", 71, false)]
    public void RequiresEscalation_PreservesServiceLevelThresholds(
        string priority,
        int overdueHours,
        bool expected)
    {
        var requiresEscalation = ServiceLevelEscalationRule.RequiresEscalation(
            priority,
            CurrentUtc.AddHours(-overdueHours),
            CurrentUtc);

        Assert.Equal(expected, requiresEscalation);
    }
}

using WorkItems.ServiceLevel;
using Xunit;

namespace WorkItems.ServiceLevel.Tests;

public sealed class ServiceLevelNotificationRuleTests
{
    private static readonly DateTimeOffset CurrentUtc =
        new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Determine_HighPriority48HoursOverdue_ReturnsEscalation()
    {
        var notificationLevel = ServiceLevelNotificationRule.Determine(
            "High",
            CurrentUtc.AddHours(-48),
            CurrentUtc);

        Assert.Equal(NotificationLevel.Escalation, notificationLevel);
    }

    [Fact]
    public void Determine_NormalPriority12HoursOverdue_ReturnsRegular()
    {
        var notificationLevel = ServiceLevelNotificationRule.Determine(
            "Normal",
            CurrentUtc.AddHours(-12),
            CurrentUtc);

        Assert.Equal(NotificationLevel.Regular, notificationLevel);
    }
}

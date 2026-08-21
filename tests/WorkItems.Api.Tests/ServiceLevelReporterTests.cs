using WorkItems.ServiceLevelReporter;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class ServiceLevelReporterTests
{
    [Theory]
    [InlineData("High", "2026-08-30T08:00:00Z", "Escalation")]
    [InlineData("Normal", "2026-08-31T20:00:00Z", "Regular")]
    public void WriteReport_UsesSharedServiceLevelPolicy(
        string priority,
        string dueAtUtc,
        string expectedOutput)
    {
        using var output = new StringWriter();

        ServiceLevelReportWriter.Write(
            [priority, dueAtUtc, "2026-09-01T08:00:00Z"],
            output);

        Assert.Equal(expectedOutput + Environment.NewLine, output.ToString());
    }
}

using System.Diagnostics;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class ServiceLevelReporterTests
{
    private static readonly DateTimeOffset CurrentUtc =
        new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("High", 48, "Escalation")]
    [InlineData("Normal", 12, "Regular")]
    public async Task Reporter_WithServiceLevelInputs_WritesOnlyClassification(
        string priority,
        int overdueHours,
        string expectedOutput)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var dueAtUtc = CurrentUtc.AddHours(-overdueHours);

        var result = await RunReporterAsync(
            priority,
            dueAtUtc,
            CurrentUtc,
            cancellationToken);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal($"{expectedOutput}{Environment.NewLine}", result.StandardOutput);
        Assert.Empty(result.StandardError);
    }

    private static async Task<ReporterProcessResult> RunReporterAsync(
        string priority,
        DateTimeOffset dueAtUtc,
        DateTimeOffset currentUtc,
        CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add(typeof(WorkItems.ServiceLevelReporter.Program).Assembly.Location);
        startInfo.ArgumentList.Add(priority);
        startInfo.ArgumentList.Add(dueAtUtc.ToString("O"));
        startInfo.ArgumentList.Add(currentUtc.ToString("O"));

        using var process = Process.Start(startInfo) ??
            throw new InvalidOperationException("無法啟動 Service Level Reporter 測試程序。");
        var standardOutputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var standardErrorTask = process.StandardError.ReadToEndAsync(cancellationToken);

        await process.WaitForExitAsync(cancellationToken);

        return new ReporterProcessResult(
            process.ExitCode,
            await standardOutputTask,
            await standardErrorTask);
    }

    private sealed record ReporterProcessResult(
        int ExitCode,
        string StandardOutput,
        string StandardError);
}

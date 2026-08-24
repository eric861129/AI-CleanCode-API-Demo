using System.Diagnostics;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class ServiceLevelReporterTests
{
    [Theory]
    [InlineData("High", "2026-08-30T08:00:00Z", "2026-09-01T08:00:00Z", "Escalation")]
    [InlineData("Normal", "2026-08-31T20:00:00Z", "2026-09-01T08:00:00Z", "Regular")]
    public async Task Reporter_WithValidArguments_WritesOnlyDecisionToStandardOutput(
        string priority,
        string dueAtUtc,
        string currentUtc,
        string expected)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var repositoryRoot = FindRepositoryRoot();
        var reporterAssembly = Path.Combine(
            repositoryRoot,
            "src",
            "WorkItems.ServiceLevelReporter",
            "bin",
            "Release",
            "net10.0",
            "WorkItems.ServiceLevelReporter.dll");
        var startInfo = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add(reporterAssembly);
        startInfo.ArgumentList.Add(priority);
        startInfo.ArgumentList.Add(dueAtUtc);
        startInfo.ArgumentList.Add(currentUtc);

        using var process = Process.Start(startInfo) ??
            throw new InvalidOperationException("無法啟動服務等級 Reporter。");
        var standardOutput = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        var standardError = await process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        Assert.Equal(0, process.ExitCode);
        Assert.Equal($"{expected}{Environment.NewLine}", standardOutput);
        Assert.Equal(string.Empty, standardError);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AiCleanCode.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ??
            throw new InvalidOperationException("找不到 Repository 根目錄。");
    }
}

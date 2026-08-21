using System.Diagnostics;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class ServiceLevelReporterTests
{
    [Theory]
    [InlineData(
        "High",
        "2026-08-30T08:00:00Z",
        "2026-09-01T08:00:00Z",
        "Escalation")]
    [InlineData(
        "Normal",
        "2026-08-31T20:00:00Z",
        "2026-09-01T08:00:00Z",
        "Regular")]
    public async Task Reporter_ClassifiesServiceLevelUsingThreePositionArguments(
        string priority,
        string dueAtUtc,
        string currentUtc,
        string expectedOutput)
    {
        var targetFrameworkDirectory = new DirectoryInfo(AppContext.BaseDirectory);
        var configurationDirectory = targetFrameworkDirectory.Parent ??
            throw new InvalidOperationException("無法判斷測試建置組態。");
        var reporterAssemblyPath = Path.Combine(
            FindRepositoryRoot(),
            "src",
            "WorkItems.ServiceLevelReporter",
            "bin",
            configurationDirectory.Name,
            targetFrameworkDirectory.Name,
            "WorkItems.ServiceLevelReporter.dll");
        Assert.True(
            File.Exists(reporterAssemblyPath),
            $"找不到 Service Level Reporter：{reporterAssemblyPath}");

        var startInfo = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add(reporterAssemblyPath);
        startInfo.ArgumentList.Add(priority);
        startInfo.ArgumentList.Add(dueAtUtc);
        startInfo.ArgumentList.Add(currentUtc);

        using var process = Process.Start(startInfo) ??
            throw new InvalidOperationException("無法啟動 Service Level Reporter。");
        var standardOutput = process.StandardOutput.ReadToEndAsync(
            TestContext.Current.CancellationToken);
        var standardError = process.StandardError.ReadToEndAsync(
            TestContext.Current.CancellationToken);

        await process.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(0, process.ExitCode);
        Assert.Equal(expectedOutput + Environment.NewLine, await standardOutput);
        Assert.Equal(string.Empty, await standardError);
    }

    private static string FindRepositoryRoot() =>
        Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            ".."));
}

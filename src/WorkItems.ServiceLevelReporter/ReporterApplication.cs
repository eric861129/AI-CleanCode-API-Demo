using System.Globalization;
using WorkItems.ServiceLevel;

namespace WorkItems.ServiceLevelReporter;

/// <summary>
/// 將位置參數轉成服務等級通知類型報告。
/// </summary>
public static class ReporterApplication
{
    /// <summary>
    /// 執行 Reporter 並將唯一成功結果寫入標準輸出。
    /// </summary>
    /// <param name="args">依序為 Priority、DueAtUtc、CurrentUtc。</param>
    /// <param name="output">標準輸出 Writer。</param>
    /// <param name="error">標準錯誤 Writer。</param>
    /// <returns>成功時為 0；參數無效時為 1。</returns>
    public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        if (args.Count != 3)
        {
            error.WriteLine("必須依序提供 Priority、DueAtUtc、CurrentUtc 三個位置參數。");
            return 1;
        }

        var priority = args[0];
        if (!string.Equals(priority, "High", StringComparison.Ordinal) &&
            !string.Equals(priority, "Normal", StringComparison.Ordinal))
        {
            error.WriteLine("Priority 只接受 High 或 Normal。");
            return 1;
        }

        if (!TryParseUtc(args[1], out var dueAtUtc))
        {
            error.WriteLine("DueAtUtc 必須是有效的 UTC 日期時間。");
            return 1;
        }

        if (!TryParseUtc(args[2], out var currentUtc))
        {
            error.WriteLine("CurrentUtc 必須是有效的 UTC 日期時間。");
            return 1;
        }

        var report = ServiceLevelEscalationPolicy.RequiresEscalation(
            priority,
            dueAtUtc,
            currentUtc)
            ? "Escalation"
            : "Regular";
        output.WriteLine(report);
        return 0;
    }

    private static bool TryParseUtc(string value, out DateTimeOffset result) =>
        DateTimeOffset.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out result);
}

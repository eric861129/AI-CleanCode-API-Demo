using System.Globalization;
using WorkItems.ServiceLevel;

namespace WorkItems.ServiceLevelReporter;

/// <summary>
/// 執行服務等級 Reporter 的參數解析與結果輸出。
/// </summary>
public static class ReporterApplication
{
    /// <summary>
    /// 依位置參數執行服務等級判定。
    /// </summary>
    /// <param name="args">依序為 Priority、DueAtUtc、CurrentUtc。</param>
    /// <param name="output">成功結果輸出。</param>
    /// <param name="error">參數錯誤輸出。</param>
    /// <returns>成功時為 0；參數錯誤時為 1。</returns>
    public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        if (args.Count != 3)
        {
            error.WriteLine("請依序提供 Priority、DueAtUtc、CurrentUtc 三個位置參數。");
            return 1;
        }

        var priority = args[0];
        if (priority is not ("High" or "Normal"))
        {
            error.WriteLine("Priority 只接受 High 或 Normal。");
            return 1;
        }

        if (!TryParseUtc(args[1], out var dueAtUtc))
        {
            error.WriteLine("DueAtUtc 必須是有效的 UTC 時間。");
            return 1;
        }

        if (!TryParseUtc(args[2], out var currentUtc))
        {
            error.WriteLine("CurrentUtc 必須是有效的 UTC 時間。");
            return 1;
        }

        var notificationLevel = ServiceLevelNotificationRule.Determine(
            priority,
            dueAtUtc,
            currentUtc);
        output.WriteLine(notificationLevel);
        return 0;
    }

    private static bool TryParseUtc(string value, out DateTimeOffset utcValue) =>
        DateTimeOffset.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out utcValue);
}

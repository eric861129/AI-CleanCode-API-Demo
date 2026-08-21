using System.Globalization;
using WorkItems.Domain.Policies;

namespace WorkItems.ServiceLevelReporter;

/// <summary>
/// 提供服務等級升級判斷的命令列進入點。
/// </summary>
public static class Program
{
    /// <summary>
    /// 依 Priority、DueAtUtc 與 CurrentUtc 輸出服務等級分類。
    /// </summary>
    /// <param name="args">依序為 Priority、DueAtUtc 與 CurrentUtc。</param>
    /// <returns>成功時為 0；輸入無效時為 1。</returns>
    public static int Main(string[] args)
    {
        if (args.Length != 3)
        {
            Console.Error.WriteLine("必須依序提供 Priority、DueAtUtc 與 CurrentUtc。");
            return 1;
        }

        if (args[0] is not ("Normal" or "High"))
        {
            Console.Error.WriteLine("Priority 只接受 Normal 或 High。");
            return 1;
        }

        if (!TryParseDateTimeOffset(args[1], out var dueAtUtc))
        {
            Console.Error.WriteLine("DueAtUtc 必須是有效的日期時間。");
            return 1;
        }

        if (!TryParseDateTimeOffset(args[2], out var currentUtc))
        {
            Console.Error.WriteLine("CurrentUtc 必須是有效的日期時間。");
            return 1;
        }

        var policy = new ServiceLevelEscalationPolicy();
        var output = policy.RequiresEscalationNotification(args[0], dueAtUtc, currentUtc)
            ? "Escalation"
            : "Regular";

        Console.WriteLine(output);
        return 0;
    }

    private static bool TryParseDateTimeOffset(string value, out DateTimeOffset parsedValue) =>
        DateTimeOffset.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AllowWhiteSpaces,
            out parsedValue);
}

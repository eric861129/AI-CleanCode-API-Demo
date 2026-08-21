using System.Globalization;
using WorkItems.Domain.Policies;

namespace WorkItems.ServiceLevelReporter;

/// <summary>
/// 將位置參數轉成服務等級政策報告。
/// </summary>
public static class ServiceLevelReportWriter
{
    /// <summary>
    /// 依 Priority、DueAtUtc 與 CurrentUtc 輸出服務等級政策結果。
    /// </summary>
    /// <param name="arguments">依序為 Priority、DueAtUtc 與 CurrentUtc。</param>
    /// <param name="output">接收報告結果的文字輸出。</param>
    public static void Write(IReadOnlyList<string> arguments, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(output);

        if (arguments.Count != 3)
        {
            throw new ArgumentException("必須提供 Priority、DueAtUtc 與 CurrentUtc。", nameof(arguments));
        }

        var dueAtUtc = DateTimeOffset.Parse(arguments[1], CultureInfo.InvariantCulture);
        var currentUtc = DateTimeOffset.Parse(arguments[2], CultureInfo.InvariantCulture);
        var policy = new ServiceLevelEscalationPolicy();
        var result = policy.RequiresEscalationNotification(
            arguments[0],
            dueAtUtc,
            currentUtc)
            ? "Escalation"
            : "Regular";

        output.WriteLine(result);
    }
}

/// <summary>
/// 提供服務等級報告工具的 Console 進入點。
/// </summary>
public static class Program
{
    /// <summary>
    /// 執行服務等級報告工具。
    /// </summary>
    /// <param name="args">依序為 Priority、DueAtUtc 與 CurrentUtc。</param>
    public static void Main(string[] args) => ServiceLevelReportWriter.Write(args, Console.Out);
}

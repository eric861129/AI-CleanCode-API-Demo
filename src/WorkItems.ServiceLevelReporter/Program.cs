using System.Globalization;
using WorkItems.ServiceLevel;

if (args.Length != 3)
{
    return ReportInputError("必須依序提供 Priority、DueAtUtc 與 CurrentUtc。");
}

var priority = args[0];
if (priority != "Normal" && priority != "High")
{
    return ReportInputError("Priority 只接受 Normal 或 High。");
}

if (!TryParseUtc(args[1], out var dueAtUtc))
{
    return ReportInputError("DueAtUtc 必須是有效的 UTC 日期時間。");
}

if (!TryParseUtc(args[2], out var currentUtc))
{
    return ReportInputError("CurrentUtc 必須是有效的 UTC 日期時間。");
}

var policy = new ServiceLevelEscalationPolicy();
var result = policy.RequiresEscalationNotification(priority, dueAtUtc, currentUtc)
    ? "Escalation"
    : "Regular";

Console.WriteLine(result);
return 0;

static bool TryParseUtc(string value, out DateTimeOffset utcDateTime) =>
    DateTimeOffset.TryParse(
        value,
        CultureInfo.InvariantCulture,
        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
        out utcDateTime);

static int ReportInputError(string message)
{
    Console.Error.WriteLine(message);
    return 1;
}

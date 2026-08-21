using System.Globalization;
using WorkItems.ServiceLevel;

if (!TryReadArguments(args, out var priority, out var dueAtUtc, out var currentUtc))
{
    return 1;
}

var policy = new ServiceLevelEscalationPolicy();
var output = policy.RequiresEscalationNotification(priority, dueAtUtc, currentUtc)
    ? "Escalation"
    : "Regular";

Console.WriteLine(output);
return 0;

static bool TryReadArguments(
    string[] arguments,
    out string priority,
    out DateTimeOffset dueAtUtc,
    out DateTimeOffset currentUtc)
{
    priority = string.Empty;
    dueAtUtc = default;
    currentUtc = default;

    if (arguments.Length != 3)
    {
        Console.Error.WriteLine("必須依序提供 Priority、DueAtUtc 與 CurrentUtc。");
        return false;
    }

    priority = arguments[0];
    if (priority is not ("Normal" or "High"))
    {
        Console.Error.WriteLine("Priority 只接受 Normal 或 High。");
        return false;
    }

    if (!TryParseUtc(arguments[1], out dueAtUtc))
    {
        Console.Error.WriteLine("DueAtUtc 必須是有效的 UTC 日期時間。");
        return false;
    }

    if (!TryParseUtc(arguments[2], out currentUtc))
    {
        Console.Error.WriteLine("CurrentUtc 必須是有效的 UTC 日期時間。");
        return false;
    }

    return true;
}

static bool TryParseUtc(string value, out DateTimeOffset utc) =>
    DateTimeOffset.TryParse(
        value,
        CultureInfo.InvariantCulture,
        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
        out utc);

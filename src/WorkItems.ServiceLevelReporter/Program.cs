using System.Globalization;
using WorkItems.Api.Policies;

if (!TryReadInput(args, out var priority, out var dueAtUtc, out var currentUtc))
{
    return 1;
}

var policy = new ServiceLevelEscalationPolicy();
var result = policy.RequiresEscalationNotification(priority, dueAtUtc, currentUtc)
    ? "Escalation"
    : "Regular";

Console.WriteLine(result);
return 0;

static bool TryReadInput(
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
    if (priority is not ("High" or "Normal"))
    {
        Console.Error.WriteLine("Priority 只接受 High 或 Normal。");
        return false;
    }

    if (!DateTimeOffset.TryParse(
            arguments[1],
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind,
            out dueAtUtc))
    {
        Console.Error.WriteLine("DueAtUtc 必須是有效的日期時間。");
        return false;
    }

    if (!DateTimeOffset.TryParse(
            arguments[2],
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind,
            out currentUtc))
    {
        Console.Error.WriteLine("CurrentUtc 必須是有效的日期時間。");
        return false;
    }

    dueAtUtc = dueAtUtc.ToUniversalTime();
    currentUtc = currentUtc.ToUniversalTime();
    return true;
}

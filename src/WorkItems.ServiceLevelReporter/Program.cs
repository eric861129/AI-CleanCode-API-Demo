using System.Globalization;
using WorkItems.ServiceLevel;

if (args.Length != 3 ||
    !TryParseUtc(args[1], out var dueAtUtc) ||
    !TryParseUtc(args[2], out var currentUtc))
{
    Console.Error.WriteLine("用法：WorkItems.ServiceLevelReporter <Priority> <DueAtUtc> <CurrentUtc>");
    return 1;
}

var decision = ServiceLevelEscalationRule.RequiresEscalation(
    args[0],
    dueAtUtc,
    currentUtc)
    ? "Escalation"
    : "Regular";

Console.WriteLine(decision);
return 0;

static bool TryParseUtc(string value, out DateTimeOffset result)
{
    if (!DateTimeOffset.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var parsed))
    {
        result = default;
        return false;
    }

    result = parsed;
    return true;
}

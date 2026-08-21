using System.Globalization;
using WorkItems.ServiceLevel;

if (args.Length != 3 ||
    !DateTimeOffset.TryParse(
        args[1],
        CultureInfo.InvariantCulture,
        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
        out var dueAtUtc) ||
    !DateTimeOffset.TryParse(
        args[2],
        CultureInfo.InvariantCulture,
        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
        out var currentUtc))
{
    Console.Error.WriteLine("請依序提供 Priority、DueAtUtc 與 CurrentUtc。");
    return 1;
}

var policy = new ServiceLevelEscalationPolicy();
var report = policy.RequiresEscalationNotification(args[0], dueAtUtc, currentUtc)
    ? "Escalation"
    : "Regular";

Console.WriteLine(report);
return 0;

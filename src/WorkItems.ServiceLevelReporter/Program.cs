using System.Globalization;
using WorkItems.Api.Policies;

if (args.Length != 3 ||
    args[0] is not ("High" or "Normal") ||
    !DateTimeOffset.TryParse(
        args[1],
        CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind,
        out var dueAtUtc) ||
    !DateTimeOffset.TryParse(
        args[2],
        CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind,
        out var currentUtc))
{
    Console.Error.WriteLine(
        "用法：WorkItems.ServiceLevelReporter <High|Normal> <DueAtUtc> <CurrentUtc>");
    return 1;
}

var policy = new ServiceLevelEscalationPolicy();
var report = policy.RequiresEscalationNotification(args[0], dueAtUtc, currentUtc)
    ? "Escalation"
    : "Regular";

Console.WriteLine(report);
return 0;

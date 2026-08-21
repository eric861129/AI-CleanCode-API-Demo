using System.Globalization;
using WorkItems.ServiceLevelReporter;

if (args.Length != 3 ||
    (args[0] != "Normal" && args[0] != "High") ||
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
        "Usage: WorkItems.ServiceLevelReporter <Normal|High> <DueAtUtc> <CurrentUtc>");
    return 1;
}

var report = new ServiceLevelReport();
Console.WriteLine(report.Classify(args[0], dueAtUtc, currentUtc));
return 0;

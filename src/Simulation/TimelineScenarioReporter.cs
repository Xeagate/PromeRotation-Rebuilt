using System.Globalization;
using System.Text;
using System.Text.Json;

namespace PromeRotation.Rebuilt.Simulation;

public sealed record TimelineCategorySummary(string Category, int EventCount, int OccurrenceCount);

public sealed record TimelineScenarioReport(
    int SchemaVersion,
    string ScenarioTitle,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    int EventCount,
    int OccurrenceCount,
    IReadOnlyList<TimelineCategorySummary> Categories,
    IReadOnlyList<TimelineOccurrence> Occurrences);

/// <summary>Creates deterministic, portable reports from offline timeline scenarios.</summary>
public static class TimelineScenarioReporter
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static TimelineScenarioReport Create(
        TimelineScenarioDocument document,
        DateTimeOffset startAt)
    {
        TimelineScenarioLoader.Validate(document);
        var occurrences = TimelineScenarioRunner.Run(document, startAt);
        var categories = document.Events
            .GroupBy(item => item.Category, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new TimelineCategorySummary(
                group.Key,
                group.Count(),
                group.Count() * 2))
            .ToArray();

        return new TimelineScenarioReport(
            1,
            document.Title,
            startAt,
            startAt.AddSeconds(document.DurationSeconds),
            document.Events.Count,
            occurrences.Count,
            categories,
            occurrences);
    }

    public static string ToJson(TimelineScenarioReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return JsonSerializer.Serialize(report, JsonOptions);
    }

    /// <summary>Exports one row per boundary using RFC 4180 CSV quoting.</summary>
    public static string ToCsv(TimelineScenarioReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        var output = new StringBuilder();
        output.AppendLine("timestamp,event_id,event_name,category,boundary");
        foreach (var item in report.Occurrences)
        {
            output.Append(Csv(item.At.ToString("O", CultureInfo.InvariantCulture))).Append(',')
                .Append(Csv(item.EventId)).Append(',')
                .Append(Csv(item.EventName)).Append(',')
                .Append(Csv(item.Category)).Append(',')
                .Append(Csv(item.IsStart ? "start" : "end"))
                .AppendLine();
        }
        return output.ToString();
    }

    private static string Csv(string value) =>
        "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
}

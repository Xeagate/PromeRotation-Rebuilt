using System.Text.Json;
using System.Text.Json.Serialization;

namespace XaiverRotation.Engine;

public static class XaiverTimelineExport
{
    public const string Format = "xaiver-timeline-execution";

    public static string Serialize(string planTitle, uint planJob, uint planTerritory,
        IReadOnlyList<XaiverTimelineJournalEntry> latestOutcomes)
    {
        ArgumentNullException.ThrowIfNull(latestOutcomes);
        return JsonSerializer.Serialize(new
        {
            format = Format,
            schemaVersion = 1,
            timeUnit = "milliseconds-relative-to-combat-start",
            rowKind = "last-recorded-outcome-per-anchor-or-step",
            acceptanceMeansHit = false,
            plan = new { title = planTitle, jobId = planJob, territoryId = planTerritory },
            entries = latestOutcomes.Select(entry => new
            {
                entry.Key, entry.Label, entry.PlannedAt, entry.ObservedAt, entry.State,
                entry.Detail, rowId = entry.Row == 0 ? (uint?)null : entry.Row,
            }).ToArray(),
        }, new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        });
    }
}

using System.Text.Json;
using System.Text.Json.Serialization;

namespace PromeRotation.Rebuilt.Simulation;

public sealed record TimelineScenarioEvent(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("startSeconds")] double StartSeconds,
    [property: JsonPropertyName("durationSeconds")] double DurationSeconds,
    [property: JsonPropertyName("category")] string Category);

public sealed record TimelineScenarioDocument(
    [property: JsonPropertyName("schemaVersion")] int SchemaVersion,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("durationSeconds")] double DurationSeconds,
    [property: JsonPropertyName("events")] IReadOnlyList<TimelineScenarioEvent> Events);

/// <summary>Loads and validates the version-1 timeline interchange format.</summary>
public static class TimelineScenarioLoader
{
    private static readonly HashSet<string> Categories = new(StringComparer.Ordinal)
    {
        "boss", "player", "mitigation", "manual", "simulated"
    };

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public static TimelineScenarioDocument Parse(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        TimelineScenarioDocument document;
        try
        {
            document = JsonSerializer.Deserialize<TimelineScenarioDocument>(json, Options)
                ?? throw new FormatException("Timeline JSON must contain an object.");
        }
        catch (JsonException exception)
        {
            throw new FormatException("Timeline JSON does not match the supported version-1 format.", exception);
        }

        Validate(document);
        return document;
    }

    public static void Validate(TimelineScenarioDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.SchemaVersion != 1)
            throw new FormatException($"Unsupported timeline schema version: {document.SchemaVersion}.");
        if (string.IsNullOrWhiteSpace(document.Title))
            throw new FormatException("Timeline title is required.");
        if (!double.IsFinite(document.DurationSeconds) || document.DurationSeconds <= 0)
            throw new FormatException("Timeline duration must be a finite positive number.");
        if (document.Events is null)
            throw new FormatException("Timeline events are required.");

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in document.Events)
        {
            if (item is null)
                throw new FormatException("Timeline events cannot contain null entries.");
            if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id))
                throw new FormatException($"Timeline event id is empty or duplicated: '{item.Id}'.");
            if (string.IsNullOrWhiteSpace(item.Name))
                throw new FormatException($"Timeline event '{item.Id}' requires a name.");
            if (!double.IsFinite(item.StartSeconds) || item.StartSeconds < 0)
                throw new FormatException($"Timeline event '{item.Id}' has an invalid start time.");
            if (!double.IsFinite(item.DurationSeconds) || item.DurationSeconds <= 0)
                throw new FormatException($"Timeline event '{item.Id}' has an invalid duration.");
            if (item.StartSeconds + item.DurationSeconds > document.DurationSeconds)
                throw new FormatException($"Timeline event '{item.Id}' extends beyond the timeline duration.");
            if (!Categories.Contains(item.Category))
                throw new FormatException($"Timeline event '{item.Id}' has an unsupported category.");
        }
    }
}

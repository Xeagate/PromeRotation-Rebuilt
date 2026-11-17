namespace PromeRotation.Rebuilt.Simulation;

public sealed record TimelineOccurrence(
    DateTimeOffset At,
    string EventId,
    string EventName,
    string Category,
    bool IsStart);

/// <summary>
/// Expands timeline blocks into a stable start/end event stream. This is descriptive
/// orchestration only; it does not infer game actions or mutate combat state.
/// </summary>
public static class TimelineScenarioRunner
{
    public static IReadOnlyList<TimelineOccurrence> Run(
        TimelineScenarioDocument document,
        DateTimeOffset startAt)
    {
        TimelineScenarioLoader.Validate(document);
        var occurrences = new List<(TimelineOccurrence Value, int SourceOrder, int BoundaryOrder)>();

        for (var index = 0; index < document.Events.Count; index++)
        {
            var item = document.Events[index];
            var start = startAt.AddSeconds(item.StartSeconds);
            var end = startAt.AddSeconds(item.StartSeconds + item.DurationSeconds);
            occurrences.Add((new TimelineOccurrence(start, item.Id, item.Name, item.Category, true), index, 0));
            occurrences.Add((new TimelineOccurrence(end, item.Id, item.Name, item.Category, false), index, 1));
        }

        return occurrences
            .OrderBy(item => item.Value.At.UtcTicks)
            .ThenBy(item => item.BoundaryOrder)
            .ThenBy(item => item.SourceOrder)
            .Select(item => item.Value)
            .ToArray();
    }
}

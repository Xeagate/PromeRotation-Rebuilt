using System.Globalization;
using System.Text;
using System.Text.Json;

namespace PromeRotation.Rebuilt.Simulation;

/// <summary>Exports full before/after state traces from an offline timeline simulation.</summary>
public static class TimelineSimulationReportExporter
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string ToJson(TimelineSimulationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return JsonSerializer.Serialize(result, JsonOptions);
    }

    /// <summary>
    /// Emits one CSV row per timeline boundary. State maps are JSON-encoded inside
    /// quoted CSV cells so ids and values remain unambiguous.
    /// </summary>
    public static string ToCsv(TimelineSimulationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var output = new StringBuilder();
        output.AppendLine("timestamp,event_id,event_name,category,boundary,outcome,action_charges_before,action_charges_after,status_stacks_before,status_stacks_after,gcd_ready_before,gcd_ready_after");
        foreach (var item in result.Trace)
        {
            output.Append(Csv(item.Occurrence.At.ToString("O", CultureInfo.InvariantCulture))).Append(',')
                .Append(Csv(item.Occurrence.EventId)).Append(',')
                .Append(Csv(item.Occurrence.EventName)).Append(',')
                .Append(Csv(item.Occurrence.Category)).Append(',')
                .Append(Csv(item.Occurrence.IsStart ? "start" : "end")).Append(',')
                .Append(Csv(item.Outcome)).Append(',')
                .Append(Csv(JsonSerializer.Serialize(item.Before.ActionCharges))).Append(',')
                .Append(Csv(JsonSerializer.Serialize(item.After.ActionCharges))).Append(',')
                .Append(Csv(JsonSerializer.Serialize(item.Before.StatusStacks))).Append(',')
                .Append(Csv(JsonSerializer.Serialize(item.After.StatusStacks))).Append(',')
                .Append(Csv(item.Before.IsGlobalCooldownReady.ToString(CultureInfo.InvariantCulture))).Append(',')
                .Append(Csv(item.After.IsGlobalCooldownReady.ToString(CultureInfo.InvariantCulture)))
                .AppendLine();
        }
        return output.ToString();
    }

    private static string Csv(string value) =>
        "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
}

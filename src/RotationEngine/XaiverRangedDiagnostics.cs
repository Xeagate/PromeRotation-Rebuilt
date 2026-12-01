namespace PromeRotation.Rebuilt.Engine;

/// <summary>Offline resource observations, not action selection or game integration.</summary>
public static class XaiverRangedDiagnostics
{
    public static IReadOnlyList<string> InspectBard(double soulVoice, double songRemainingSeconds,
        double plannedSongSeconds)
    {
        Validate(soulVoice, 100, nameof(soulVoice));
        Validate(songRemainingSeconds, 45, nameof(songRemainingSeconds));
        Validate(plannedSongSeconds, 45, nameof(plannedSongSeconds));
        var notes = new List<string>();
        if (soulVoice == 100) notes.Add("Soul Voice is capped.");
        if (songRemainingSeconds == 0) notes.Add("No remaining song duration.");
        if (songRemainingSeconds > plannedSongSeconds)
            notes.Add("Remaining song duration exceeds the configured comparison interval.");
        return notes.AsReadOnly();
    }

    public static IReadOnlyList<string> InspectDancer(double esprit, int feathers, bool dancing)
    {
        Validate(esprit, 100, nameof(esprit));
        Validate(feathers, 4, nameof(feathers));
        var notes = new List<string>();
        if (esprit == 100) notes.Add("Esprit is capped.");
        if (feathers == 4) notes.Add("Fourfold Feathers are capped.");
        if (dancing) notes.Add("Dance sequence is active.");
        return notes.AsReadOnly();
    }

    // Resource-only advisory output; no skill IDs, readiness inference or execution.
    public static IReadOnlyList<string> AdviseBard(double soulVoice, double songRemainingSeconds,
        double plannedSongSeconds, bool inCombat, bool hasTarget)
    {
        var notes = InspectBard(soulVoice, songRemainingSeconds, plannedSongSeconds);
        return inCombat && hasTarget ? notes : Array.Empty<string>();
    }

    public static IReadOnlyList<string> AdviseDancer(double esprit, int feathers, bool dancing,
        bool inCombat, bool hasTarget)
    {
        var notes = InspectDancer(esprit, feathers, dancing);
        return inCombat && hasTarget ? notes : Array.Empty<string>();
    }

    private static void Validate(double value, double maximum, string name)
    {
        if (!double.IsFinite(value) || value < 0 || value > maximum)
            throw new ArgumentOutOfRangeException(name);
    }
}

namespace XaiverRotation.Engine;

public enum XaiverMeleeFinisherTarget { None, Self, Enemy }

/// <summary>The target belongs to the observed transformed action, never the placeholder button.</summary>
public static class XaiverMeleeFinisherTargets
{
    public static XaiverMeleeFinisherTarget ForBlitz(string? adjusted) => adjusted switch
    {
        "Elixir Field" or "Elixir Burst" or "Flint Strike" or "Rising Phoenix" => XaiverMeleeFinisherTarget.Self,
        "Celestial Revolution" or "Tornado Kick" or "Phantom Rush" => XaiverMeleeFinisherTarget.Enemy,
        _ => XaiverMeleeFinisherTarget.None,
    };

    public static XaiverMeleeFinisherTarget ForIaijutsu(string? adjusted, int sen, bool area) => (adjusted, sen) switch
    {
        ("Midare Setsugekka" or "Tendo Setsugekka", 3) => XaiverMeleeFinisherTarget.Enemy,
        ("Tenka Goken" or "Tendo Goken", 2) when area => XaiverMeleeFinisherTarget.Self,
        _ => XaiverMeleeFinisherTarget.None,
    };

    public static XaiverMeleeFinisherTarget ForKaeshi(string? adjusted) => adjusted switch
    {
        "Kaeshi: Goken" or "Tendo Kaeshi Goken" => XaiverMeleeFinisherTarget.Self,
        "Kaeshi: Setsugekka" or "Tendo Kaeshi Setsugekka" => XaiverMeleeFinisherTarget.Enemy,
        _ => XaiverMeleeFinisherTarget.None,
    };
}

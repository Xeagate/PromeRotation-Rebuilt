namespace PromeRotation.Rebuilt.Engine;

/// <summary>Planned elapsed seconds per song, not the remaining game gauge time.</summary>
public readonly record struct XaiverBardSongDurations(int WanderersMinuet, int MagesBallad, int ArmysPaeon)
{
    public const int MaxSeconds = 45;
    public const int MinSeconds = 1;
    public const int DefaultMinuet = 42;
    public const int DefaultBallad = 42;
    public const int DefaultPaeon = 33;

    public static XaiverBardSongDurations Default => new(DefaultMinuet, DefaultBallad, DefaultPaeon);

    public XaiverBardSongDurations Normalize() => new(
        ValidOrDefault(WanderersMinuet, DefaultMinuet),
        ValidOrDefault(MagesBallad, DefaultBallad),
        ValidOrDefault(ArmysPaeon, DefaultPaeon));

    private static int ValidOrDefault(int seconds, int fallback) =>
        seconds is >= MinSeconds and <= MaxSeconds ? seconds : fallback;
}

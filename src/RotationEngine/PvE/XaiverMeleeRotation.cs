namespace XaiverRotation.Engine;

public enum XaiverMeleeJob { Monk, Dragoon, Ninja, Samurai, Reaper, Viper }

public enum XaiverMeleeIntent
{
    None, SingleCombo, AreaCombo,
    MasterfulBlitz, SingleChakra, AreaChakra, Brotherhood,
    Geirskogul, Nastrond, Stardiver, BattleLitany,
    Ninjutsu, SingleNinki, AreaNinki, Bunshin,
    Iaijutsu, TsubameGaeshi, Shinten, Kyuten,
    ShroudFollowUp, BloodStalk, GrimSwathe, Enshroud,
    Reawaken, ReawakenFollowUp, SerpentsIre
}

/// <summary>
/// Primary resource is Chakra, Ninki, Kenki, Soul, or Serpent Offerings according to job.
/// SecondaryResource is Reaper Shroud. Ready observations include range and action upgrades.
/// </summary>
public sealed record XaiverMeleeState(
    XaiverMeleeJob Job, bool InCombat, bool HasTarget, bool AreaMode, bool GcdReady, bool CanWeave,
    bool BurstWindow, int PrimaryResource, IReadOnlySet<XaiverMeleeIntent> Ready,
    int SecondaryResource = 0, bool LifeOfTheDragon = false, bool FreeReawaken = false, bool FreeEnshroud = false);

public readonly record struct XaiverMeleePlan(XaiverMeleeIntent Gcd, XaiverMeleeIntent OffGcd);

public static partial class XaiverMeleeRotation
{
    public static XaiverMeleePlan Evaluate(XaiverMeleeState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(state.Ready);
        if (!Enum.IsDefined(state.Job))
            throw new ArgumentOutOfRangeException(nameof(state));
        ArgumentOutOfRangeException.ThrowIfNegative(state.PrimaryResource);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(state.PrimaryResource, state.Job switch
        {
            XaiverMeleeJob.Monk => 10,
            XaiverMeleeJob.Dragoon => 0,
            _ => 100
        });
        ArgumentOutOfRangeException.ThrowIfNegative(state.SecondaryResource);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(state.SecondaryResource, 100);
        if (!state.InCombat || !state.HasTarget)
            return default;

        var gcd = state.Job switch
        {
            XaiverMeleeJob.Monk => MonkGcd(state),
            XaiverMeleeJob.Ninja => NinjaGcd(state),
            XaiverMeleeJob.Samurai => SamuraiGcd(state),
            XaiverMeleeJob.Reaper => ReaperGcd(state),
            XaiverMeleeJob.Viper => ViperGcd(state),
            _ => XaiverMeleeIntent.None
        };
        if (gcd == XaiverMeleeIntent.None)
            gcd = Mode(state, XaiverMeleeIntent.SingleCombo, XaiverMeleeIntent.AreaCombo);

        var offGcd = state.Job switch
        {
            XaiverMeleeJob.Monk => MonkOffGcd(state),
            XaiverMeleeJob.Dragoon => DragoonOffGcd(state),
            XaiverMeleeJob.Ninja => NinjaOffGcd(state),
            XaiverMeleeJob.Samurai => SamuraiOffGcd(state),
            XaiverMeleeJob.Reaper => ReaperOffGcd(state),
            XaiverMeleeJob.Viper => ViperOffGcd(state),
            _ => XaiverMeleeIntent.None
        };
        return new(state.GcdReady ? gcd : default, state.CanWeave ? offGcd : default);
    }

    private static XaiverMeleeIntent Mode(XaiverMeleeState state, XaiverMeleeIntent single, XaiverMeleeIntent area) =>
        state.AreaMode && state.Ready.Contains(area) ? area : FirstReady(state.Ready, single);

    private static XaiverMeleeIntent FirstReady(IReadOnlySet<XaiverMeleeIntent> ready, params XaiverMeleeIntent[] actions) =>
        Array.Find(actions, ready.Contains);
}

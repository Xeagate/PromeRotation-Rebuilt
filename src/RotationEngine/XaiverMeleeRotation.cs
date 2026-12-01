namespace PromeRotation.Rebuilt.Engine;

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

public static class XaiverMeleeRotation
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

        var ready = state.Ready;
        var gcd = state.Job switch
        {
            XaiverMeleeJob.Monk => FirstReady(ready, XaiverMeleeIntent.MasterfulBlitz),
            XaiverMeleeJob.Ninja => FirstReady(ready, XaiverMeleeIntent.Ninjutsu),
            XaiverMeleeJob.Samurai => FirstReady(ready, XaiverMeleeIntent.TsubameGaeshi, XaiverMeleeIntent.Iaijutsu),
            XaiverMeleeJob.Reaper => FirstReady(ready, XaiverMeleeIntent.ShroudFollowUp),
            XaiverMeleeJob.Viper when state.PrimaryResource >= 50 || state.FreeReawaken =>
                FirstReady(ready, XaiverMeleeIntent.ReawakenFollowUp, XaiverMeleeIntent.Reawaken),
            XaiverMeleeJob.Viper => FirstReady(ready, XaiverMeleeIntent.ReawakenFollowUp),
            _ => XaiverMeleeIntent.None
        };
        if (gcd == XaiverMeleeIntent.None)
            gcd = Mode(state, XaiverMeleeIntent.SingleCombo, XaiverMeleeIntent.AreaCombo);

        var offGcd = state.Job switch
        {
            XaiverMeleeJob.Monk => SelectMonkOffGcd(state),
            XaiverMeleeJob.Dragoon when state.LifeOfTheDragon => FirstReady(ready, XaiverMeleeIntent.Stardiver, XaiverMeleeIntent.Nastrond),
            XaiverMeleeJob.Dragoon when state.BurstWindow => FirstReady(ready, XaiverMeleeIntent.BattleLitany, XaiverMeleeIntent.Geirskogul),
            XaiverMeleeJob.Ninja when state.PrimaryResource >= 50 && state.BurstWindow && ready.Contains(XaiverMeleeIntent.Bunshin) =>
                XaiverMeleeIntent.Bunshin,
            XaiverMeleeJob.Ninja when state.PrimaryResource >= (state.BurstWindow ? 50 : 90) =>
                Mode(state, XaiverMeleeIntent.SingleNinki, XaiverMeleeIntent.AreaNinki),
            XaiverMeleeJob.Samurai when state.PrimaryResource >= (state.BurstWindow ? 25 : 85) =>
                Mode(state, XaiverMeleeIntent.Shinten, XaiverMeleeIntent.Kyuten),
            XaiverMeleeJob.Reaper when (state.SecondaryResource >= 50 || state.FreeEnshroud) &&
                (state.BurstWindow || state.SecondaryResource == 100) && ready.Contains(XaiverMeleeIntent.Enshroud) =>
                XaiverMeleeIntent.Enshroud,
            XaiverMeleeJob.Reaper when state.PrimaryResource >= 50 =>
                Mode(state, XaiverMeleeIntent.BloodStalk, XaiverMeleeIntent.GrimSwathe),
            XaiverMeleeJob.Viper when state.BurstWindow && !state.FreeReawaken => FirstReady(ready, XaiverMeleeIntent.SerpentsIre),
            _ => XaiverMeleeIntent.None
        };
        return new(state.GcdReady ? gcd : default, state.CanWeave ? offGcd : default);
    }

    private static XaiverMeleeIntent SelectMonkOffGcd(XaiverMeleeState state)
    {
        var chakra = state.PrimaryResource >= 5
            ? Mode(state, XaiverMeleeIntent.SingleChakra, XaiverMeleeIntent.AreaChakra) : XaiverMeleeIntent.None;
        return chakra == XaiverMeleeIntent.None && state.BurstWindow
            ? FirstReady(state.Ready, XaiverMeleeIntent.Brotherhood) : chakra;
    }

    private static XaiverMeleeIntent Mode(XaiverMeleeState state, XaiverMeleeIntent single, XaiverMeleeIntent area) =>
        state.AreaMode && state.Ready.Contains(area) ? area : FirstReady(state.Ready, single);

    private static XaiverMeleeIntent FirstReady(IReadOnlySet<XaiverMeleeIntent> ready, params XaiverMeleeIntent[] actions) =>
        Array.Find(actions, ready.Contains);
}

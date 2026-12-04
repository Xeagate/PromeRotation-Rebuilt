using PromeRotation.Rebuilt.Engine;
namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverRangedAutoPolicyTests
{
    internal static void Run()
    {
        if (!XaiverRangedAutoPolicy.MayFinishDance("Double Standard Finish", 2) ||
            !XaiverRangedAutoPolicy.MayFinishDance("Quadruple Technical Finish", 4) ||
            XaiverRangedAutoPolicy.MayFinishDance("Standard Finish", 1) ||
            XaiverRangedAutoPolicy.MayFinishDance("Technical Finish", 2) ||
            XaiverRangedAutoPolicy.MayFinishDance("Unknown", 4))
            throw new Exception("Dance finish could bypass completion or known action checks.");
        if (!XaiverRangedAutoPolicy.IsDancerStepRow(15999, "Emboite") ||
            XaiverRangedAutoPolicy.IsDancerStepRow(17075, "Emboite") ||
            XaiverRangedAutoPolicy.IsDancerStepRow(15999, "Jete") ||
            !XaiverRangedAutoPolicy.IsDancerFinishRow("Technical Step", 16196, "Quadruple Technical Finish") ||
            !XaiverRangedAutoPolicy.IsDancerFinishRow("Technical Step", 33218, "Quadruple Technical Finish") ||
            XaiverRangedAutoPolicy.IsDancerFinishRow("Standard Step", 33218, "Quadruple Technical Finish") ||
            XaiverRangedAutoPolicy.IsDancerFinishRow("Technical Step", 17466, "Quadruple Technical Finish"))
            throw new Exception("Dancer must reject same-name NPC and cross-family finish rows.");
        if (!XaiverRangedAutoPolicy.TargetInDanceFinishRange(-1) ||
            !XaiverRangedAutoPolicy.TargetInDanceFinishRange(15) ||
            XaiverRangedAutoPolicy.TargetInDanceFinishRange(15.01f) ||
            XaiverRangedAutoPolicy.TargetInDanceFinishRange(float.NaN) ||
            XaiverRangedAutoPolicy.TargetInDanceFinishRange(float.NegativeInfinity))
            throw new Exception("Dance finish needs a valid hitbox distance; being inside the hitbox still counts.");
        var all = new HashSet<XaiverBardAction> { XaiverBardAction.WanderersMinuet, XaiverBardAction.MagesBallad, XaiverBardAction.ArmysPaeon };
        if (XaiverRangedAutoPolicy.NextSong("WanderersMinuetLastPlayed", all) != XaiverBardAction.MagesBallad ||
            XaiverRangedAutoPolicy.NextSong("MagesBallad", all) != XaiverBardAction.ArmysPaeon ||
            XaiverRangedAutoPolicy.NextSong("ArmysPaeonLastPlayed", all) != XaiverBardAction.WanderersMinuet ||
            XaiverRangedAutoPolicy.NextSong("WanderersMinuetLastPlayed", new HashSet<XaiverBardAction>()) != XaiverBardAction.None)
            throw new Exception("Song order or unavailable-song handling regressed.");
        if (XaiverRangedAutoPolicy.SongTransition("WanderersMinuet", "WanderersMinuetLastPlayed", 3, all) != XaiverBardAction.MagesBallad ||
            XaiverRangedAutoPolicy.SongTransition("MagesBallad", "MagesBalladLastPlayed", 2, all) != XaiverBardAction.ArmysPaeon ||
            XaiverRangedAutoPolicy.SongTransition("ArmysPaeon", "ArmysPaeonLastPlayed", 12, all) != XaiverBardAction.WanderersMinuet ||
            XaiverRangedAutoPolicy.SongTransition("ArmysPaeon", "ArmysPaeonLastPlayed", 12.01, all) != XaiverBardAction.None)
            throw new Exception("Bard did not observe song-specific early transition timing.");
        var synced = new HashSet<XaiverBardAction> { XaiverBardAction.MagesBallad };
        if (XaiverRangedAutoPolicy.SongTransition("None", "MagesBalladLastPlayed", 0, synced) != XaiverBardAction.MagesBallad ||
            XaiverRangedAutoPolicy.SongTransition("MagesBallad", "MagesBalladLastPlayed", 1, synced) != XaiverBardAction.None)
            throw new Exception("A level-synced Bard must restart a ready sole song, never clip it into itself.");
        if (!XaiverRangedAutoPolicy.IsBardMidcycleApexWindow("MagesBallad", 20, 100, false) ||
            XaiverRangedAutoPolicy.IsBardMidcycleApexWindow("MagesBallad", 20, 85, false) ||
            XaiverRangedAutoPolicy.IsBardMidcycleApexWindow("MagesBallad", 20, 100, true) ||
            XaiverRangedAutoPolicy.IsBardMidcycleApexWindow("MagesBallad", 22.1, 100, false) ||
            XaiverRangedAutoPolicy.IsBardMidcycleApexWindow("MagesBallad", 17.9, 100, false) ||
            XaiverRangedAutoPolicy.IsBardMidcycleApexWindow("ArmysPaeon", 20, 100, false))
            throw new Exception("Mid-cycle Apex needs the actual Ballad window, Blast access and no imminent party burst.");
        var fallback = new HashSet<XaiverBardAction> { XaiverBardAction.ArmysPaeon };
        if (XaiverRangedAutoPolicy.SongTransition("WanderersMinuet", "WanderersMinuetLastPlayed", 1, fallback) != XaiverBardAction.None ||
            XaiverRangedAutoPolicy.SongTransition("None", "WanderersMinuetLastPlayed", 0, fallback) != XaiverBardAction.ArmysPaeon)
            throw new Exception("Bard opportunistically changed a live song or lost the expired-song fallback.");
    }
}

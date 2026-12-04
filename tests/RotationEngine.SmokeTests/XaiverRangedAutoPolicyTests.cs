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
        var all = new HashSet<XaiverBardAction> { XaiverBardAction.WanderersMinuet, XaiverBardAction.MagesBallad, XaiverBardAction.ArmysPaeon };
        if (XaiverRangedAutoPolicy.NextSong("Wanderer", all) != XaiverBardAction.MagesBallad ||
            XaiverRangedAutoPolicy.NextSong("Mage", all) != XaiverBardAction.ArmysPaeon ||
            XaiverRangedAutoPolicy.NextSong("Army", all) != XaiverBardAction.WanderersMinuet ||
            XaiverRangedAutoPolicy.NextSong("Wanderer", new HashSet<XaiverBardAction>()) != XaiverBardAction.None)
            throw new Exception("Song order or unavailable-song handling regressed.");
    }
}

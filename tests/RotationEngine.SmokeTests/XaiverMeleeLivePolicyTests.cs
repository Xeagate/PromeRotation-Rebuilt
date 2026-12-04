using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverMeleeLivePolicyTests
{
    internal static void Run()
    {
        static void Check(XaiverMudraProgress progress, bool area, string spell, XaiverMudraDecision expected)
        {
            if (XaiverMeleeLivePolicy.NextMudra(progress, area, spell) != expected)
                throw new Exception($"Unexpected mudra transition {progress}, {area}, {spell}.");
        }
        Check(XaiverMudraProgress.AwaitingFirst, false, "Ninjutsu", XaiverMudraDecision.Wait);
        Check(XaiverMudraProgress.AwaitingFirst, false, "Fuma Shuriken", XaiverMudraDecision.EnterChi);
        Check(XaiverMudraProgress.AwaitingFirst, true, "Fuma Shuriken", XaiverMudraDecision.EnterTen);
        Check(XaiverMudraProgress.AwaitingSecond, false, "Fuma Shuriken", XaiverMudraDecision.Wait);
        Check(XaiverMudraProgress.AwaitingSecond, false, "Raiton", XaiverMudraDecision.Cast);
        Check(XaiverMudraProgress.AwaitingSecond, true, "Katon", XaiverMudraDecision.Cast);
        Check(XaiverMudraProgress.AwaitingSecond, true, "Raiton", XaiverMudraDecision.Reject);
        Check(XaiverMudraProgress.AwaitingSecond, false, "Rabbit Medium", XaiverMudraDecision.Reject);
    }
}

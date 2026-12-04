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
        Check(XaiverMudraProgress.AwaitingSingle, false, "Ninjutsu", XaiverMudraDecision.Wait);
        Check(XaiverMudraProgress.AwaitingSingle, false, "Fuma Shuriken", XaiverMudraDecision.Cast);
        Check(XaiverMudraProgress.AwaitingSingle, false, "Raiton", XaiverMudraDecision.Reject);

        if (!XaiverMeleeLivePolicy.CanGainNinkiFromMug(60) || XaiverMeleeLivePolicy.CanGainNinkiFromMug(61))
            throw new Exception("NIN must reserve 40 gauge for Mug/Dokumori without overcapping.");

        var generations = new[] { "First Generation", "Second Generation", "Third Generation", "Fourth Generation" };
        for (int i = 0; i < generations.Length; i++)
            if (XaiverMeleeLivePolicy.ViperTributeAction(90, 4 - i) != generations[i] ||
                XaiverMeleeLivePolicy.ViperTributeAction(96, 5 - i) != generations[i])
                throw new Exception("VPR must advance only through the verified level-specific generation order.");
        if (XaiverMeleeLivePolicy.ViperTributeAction(96, 1) != "Ouroboros" ||
            XaiverMeleeLivePolicy.ViperTributeAction(90, 5) is not null)
            throw new Exception("VPR must gate Ouroboros by the higher level sequence.");
    }
}

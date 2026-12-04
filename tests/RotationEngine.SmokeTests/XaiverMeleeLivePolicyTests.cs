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

        if (XaiverMeleeLivePolicy.CanStartViperReawaken(50, 0, 8, 30, 30) ||
            !XaiverMeleeLivePolicy.CanStartViperReawaken(50, 0, 8.1f, 30, 30) ||
            !XaiverMeleeLivePolicy.CanStartViperReawaken(50, 0, null, 30, 30) ||
            !XaiverMeleeLivePolicy.CanStartViperReawaken(100, 0, 5, 30, 30) ||
            XaiverMeleeLivePolicy.CanStartViperReawaken(50, 0, null, 9, 30) ||
            !XaiverMeleeLivePolicy.CanStartViperReawaken(0, 3, 5, 2, 2) ||
            !XaiverMeleeLivePolicy.CanStartViperReawaken(50, 0, null, null, null) ||
            XaiverMeleeLivePolicy.CanStartViperReawaken(49, 0, null, 30, 30))
            throw new Exception("VPR must respect live buff coverage, actual Ire cooldown, and free/overcap spends.");

        if (XaiverMeleeLivePolicy.CanStartReaperEnshroud(50, 0, 8, 0, 30, false, false) ||
            !XaiverMeleeLivePolicy.CanStartReaperEnshroud(50, 0, 8.1f, 0, 30, false, false) ||
            !XaiverMeleeLivePolicy.CanStartReaperEnshroud(50, 0, 3, 10, 30, false, false) ||
            !XaiverMeleeLivePolicy.CanStartReaperEnshroud(0, 4, 5, 0, 30, false, false) ||
            !XaiverMeleeLivePolicy.CanStartReaperEnshroud(100, 0, 3, 0, 30, false, false) ||
            !XaiverMeleeLivePolicy.CanStartReaperEnshroud(50, 0, null, 0, null, false, false) ||
            XaiverMeleeLivePolicy.CanStartReaperEnshroud(100, 0, null, 0, 8, false, false) ||
            XaiverMeleeLivePolicy.CanStartReaperEnshroud(100, 0, null, 10, 30, true, false) ||
            XaiverMeleeLivePolicy.CanStartReaperEnshroud(100, 0, null, 10, 30, false, true))
            throw new Exception("RPR must reserve shroud only for a known imminent window and not cancel existing procs.");

        if (XaiverMeleeLivePolicy.CanUseDragoonLanceCharge(6) ||
            !XaiverMeleeLivePolicy.CanUseDragoonLanceCharge(6.1f) ||
            !XaiverMeleeLivePolicy.CanUseDragoonLanceCharge(null))
            throw new Exception("DRG must hold Lance Charge briefly only for a known near-ready Litany.");

        if (XaiverMeleeLivePolicy.SamuraiAoeFinisher(0, 30, true, false) != "Mangetsu" ||
            XaiverMeleeLivePolicy.SamuraiAoeFinisher(30, 0, false, true) != "Oka" ||
            XaiverMeleeLivePolicy.SamuraiAoeFinisher(30, 20, false, true) != "Mangetsu")
            throw new Exception("SAM AoE must maintain Fugetsu/Fuka before selecting a missing Sen.");

        foreach (var (route, second, enter, result, wrong) in new[]
        {
            (XaiverMudraRoute.Hyosho, "Jin", XaiverMudraDecision.EnterJin, "Hyosho Ranryu", "Goka Mekkyaku"),
            (XaiverMudraRoute.Goka, "Ten", XaiverMudraDecision.EnterTen, "Goka Mekkyaku", "Katon"),
        })
        {
            if (XaiverMeleeLivePolicy.MudraStarter(route) != "Chi" ||
                XaiverMeleeLivePolicy.MudraSecond(route) != second ||
                XaiverMeleeLivePolicy.MudraResult(route) != result ||
                XaiverMeleeLivePolicy.NextMudra(XaiverMudraProgress.AwaitingFirst, route, "Ninjutsu") != XaiverMudraDecision.Wait ||
                XaiverMeleeLivePolicy.NextMudra(XaiverMudraProgress.AwaitingFirst, route, result) != XaiverMudraDecision.Reject ||
                XaiverMeleeLivePolicy.NextMudra(XaiverMudraProgress.AwaitingFirst, route, "Fuma Shuriken") != enter ||
                XaiverMeleeLivePolicy.NextMudra(XaiverMudraProgress.AwaitingSecond, route, "Fuma Shuriken") != XaiverMudraDecision.Wait ||
                XaiverMeleeLivePolicy.NextMudra(XaiverMudraProgress.AwaitingSecond, route, result) != XaiverMudraDecision.Cast ||
                XaiverMeleeLivePolicy.NextMudra(XaiverMudraProgress.AwaitingSecond, route, wrong) != XaiverMudraDecision.Reject ||
                XaiverMeleeLivePolicy.NextMudra(XaiverMudraProgress.AwaitingSecond, route, "Rabbit Medium") != XaiverMudraDecision.Reject)
                throw new Exception("Kassatsu routes must confirm both observed forms and refuse substitutions.");
        }
        if (!XaiverMeleeLivePolicy.IsVerifiedMudraId("Jin", 18807) ||
            !XaiverMeleeLivePolicy.IsVerifiedMudraId("Chi", 2261) ||
            XaiverMeleeLivePolicy.IsVerifiedMudraId("Jin", 18805) ||
            XaiverMeleeLivePolicy.IsVerifiedMudraId("Ten", 0))
            throw new Exception("Mudra substitutions are limited to the verified same-name PvE rows.");

        const XaiverMudraRoute suiton = XaiverMudraRoute.Suiton;
        if (XaiverMeleeLivePolicy.MudraStarter(suiton) != "Ten" ||
            XaiverMeleeLivePolicy.MudraSecond(suiton) != "Chi" ||
            XaiverMeleeLivePolicy.MudraThird(suiton) != "Jin" ||
            XaiverMeleeLivePolicy.NextMudra(XaiverMudraProgress.AwaitingFirst, suiton, "Fuma Shuriken") != XaiverMudraDecision.EnterChi ||
            XaiverMeleeLivePolicy.NextMudra(XaiverMudraProgress.AwaitingSecond, suiton, "Fuma Shuriken") != XaiverMudraDecision.Wait ||
            XaiverMeleeLivePolicy.NextMudra(XaiverMudraProgress.AwaitingSecond, suiton, "Raiton") != XaiverMudraDecision.EnterJin ||
            XaiverMeleeLivePolicy.NextMudra(XaiverMudraProgress.AwaitingSecond, suiton, "Suiton") != XaiverMudraDecision.Reject ||
            XaiverMeleeLivePolicy.NextMudra(XaiverMudraProgress.AwaitingThird, suiton, "Raiton") != XaiverMudraDecision.Wait ||
            XaiverMeleeLivePolicy.NextMudra(XaiverMudraProgress.AwaitingThird, suiton, "Suiton") != XaiverMudraDecision.Cast ||
            XaiverMeleeLivePolicy.NextMudra(XaiverMudraProgress.AwaitingThird, suiton, "Rabbit Medium") != XaiverMudraDecision.Reject ||
            XaiverMeleeLivePolicy.NextMudra(XaiverMudraProgress.AwaitingThird, suiton, "Katon") != XaiverMudraDecision.Reject)
            throw new Exception("Suiton must confirm Ten, Chi and Jin through native Fuma, Raiton and Suiton.");

        if (!XaiverMeleeLivePolicy.CanBeginSuiton(true, true, false, false, false, null) ||
            !XaiverMeleeLivePolicy.CanBeginSuiton(true, true, false, false, true, 6) ||
            XaiverMeleeLivePolicy.CanBeginSuiton(true, true, false, false, true, 6.1f) ||
            XaiverMeleeLivePolicy.CanBeginSuiton(true, true, false, false, true, null) ||
            XaiverMeleeLivePolicy.CanBeginSuiton(true, false, false, false, false, null) ||
            XaiverMeleeLivePolicy.CanBeginSuiton(false, true, false, false, false, null) ||
            XaiverMeleeLivePolicy.CanBeginSuiton(true, true, true, false, false, null) ||
            XaiverMeleeLivePolicy.CanBeginSuiton(true, true, false, true, false, null))
            throw new Exception("Suiton must not start outside an available burst or with disabled or conflicting actions.");

        if (!XaiverMeleeLivePolicy.CanFinishSuitonBurst(true, true, true) ||
            XaiverMeleeLivePolicy.CanFinishSuitonBurst(true, false, true) ||
            XaiverMeleeLivePolicy.CanFinishSuitonBurst(true, true, false) ||
            XaiverMeleeLivePolicy.CanFinishSuitonBurst(false, true, true))
            throw new Exception("Trick Attack/Kunai must wait for the same target and observed Shadow Walker.");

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

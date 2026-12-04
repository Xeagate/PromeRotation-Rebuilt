using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverCasterRotationTests
{
    public static void Run()
    {
        var ready = new HashSet<XaiverCasterIntent>(Enum.GetValues<XaiverCasterIntent>());
        var state = new XaiverCasterState(true, true, false, true, true, false, ready);

        Check(XaiverCasterRotation.EvaluateBlackMage(state, 2, 2, true), XaiverCasterIntent.Xenoglossy, XaiverCasterIntent.None);
        Check(XaiverCasterRotation.EvaluateBlackMage(state with { AreaMode = true }, 2, 2, false), XaiverCasterIntent.Foul, XaiverCasterIntent.None);
        Check(XaiverCasterRotation.EvaluateBlackMage(state, 0, 2, false), XaiverCasterIntent.IcePhaseSpell, XaiverCasterIntent.Amplifier);

        var area = state with { AreaMode = true };
        Check(XaiverCasterRotation.EvaluateSummoner(area, 0), XaiverCasterIntent.DemiSummon, XaiverCasterIntent.EnergySiphon);
        ready.Remove(XaiverCasterIntent.DemiSummon);
        Check(XaiverCasterRotation.EvaluateSummoner(area, 1), XaiverCasterIntent.ElementalSpell, XaiverCasterIntent.Painflare);
        ready.Remove(XaiverCasterIntent.ElementalSpell);
        Check(XaiverCasterRotation.EvaluateSummoner(state, 1), XaiverCasterIntent.ElementalSummon, XaiverCasterIntent.Fester);

        ready.Remove(XaiverCasterIntent.ScorchOrResolution);
        Check(XaiverCasterRotation.EvaluateRedMage(area, 50, 50, 0), XaiverCasterIntent.AreaMeleeStarter, XaiverCasterIntent.None);
        Check(XaiverCasterRotation.EvaluateRedMage(area, 49, 50, 0), XaiverCasterIntent.AreaFiller, XaiverCasterIntent.None);
        Check(XaiverCasterRotation.EvaluateRedMage(state, 15, 15, 2), XaiverCasterIntent.MeleeFollowUp, XaiverCasterIntent.None);
        Check(XaiverCasterRotation.EvaluateRedMage(state with { BurstWindow = true }, 10, 20, 3),
            XaiverCasterIntent.Verholy, XaiverCasterIntent.Embolden);
        Check(XaiverCasterRotation.EvaluateRedMage(state, 20, 10, 3), XaiverCasterIntent.Verflare, XaiverCasterIntent.None);

        Check(XaiverCasterRotation.EvaluatePictomancer(state, 49, 5, false, false, false),
            XaiverCasterIntent.HolyInWhite, XaiverCasterIntent.None);
        Check(XaiverCasterRotation.EvaluatePictomancer(state, 50, 0, false, false, false),
            XaiverCasterIntent.SingleFiller, XaiverCasterIntent.SubtractivePalette);
        Check(XaiverCasterRotation.EvaluatePictomancer(state, 100, 5, true, true, false),
            XaiverCasterIntent.CometInBlack, XaiverCasterIntent.None);
        Check(XaiverCasterRotation.EvaluatePictomancer(state, 0, 0, false, false, true),
            XaiverCasterIntent.SingleFiller, XaiverCasterIntent.SubtractivePalette);
        Check(XaiverCasterRotation.EvaluatePictomancer(state with { GcdReady = false, CanWeave = false },
            100, 5, false, false, true), XaiverCasterIntent.None, XaiverCasterIntent.None);
        Check(XaiverCasterRotation.EvaluateSummoner(state with { HasTarget = false }, 2),
            XaiverCasterIntent.None, XaiverCasterIntent.None);
    }

    private static void Check(XaiverCasterPlan plan, XaiverCasterIntent gcd, XaiverCasterIntent offGcd)
    {
        if (plan != new XaiverCasterPlan(gcd, offGcd))
            throw new Exception($"Expected {gcd}/{offGcd}, observed {plan}.");
    }
}

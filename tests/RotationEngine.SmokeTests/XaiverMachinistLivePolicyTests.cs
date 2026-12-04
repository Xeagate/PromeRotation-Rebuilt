using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverMachinistLivePolicyTests
{
    public static void Run()
    {
        static XaiverMachinistBurstDecision Step(float gcd = 1.2f, bool area = false, int level = 100,
            int heat = 50, bool overheated = false, bool wildfire = true, bool hypercharge = true,
            bool pending = false, float debuff = 0, bool free = false, bool fullMetal = false) =>
            XaiverMachinistLivePolicy.SelectBurstWeave(area, level, heat, overheated, gcd,
                wildfire, hypercharge, pending, debuff, free, fullMetal);

        static void Expect(XaiverMachinistBurstDecision actual, XaiverMachinistBurstDecision expected, string name)
        {
            if (actual != expected)
                throw new Exception($"MCH live policy {name}: expected {expected}; got {actual}.");
        }

        Expect(Step(gcd: 1.41f), XaiverMachinistBurstDecision.HoldWeave, "wait for late Wildfire");
        Expect(Step(gcd: 1.4f, level: 45), XaiverMachinistBurstDecision.ApplyWildfire, "Wildfire unlock");
        Expect(Step(gcd: 0.9f), XaiverMachinistBurstDecision.ApplyWildfire, "minimum legal weave");
        Expect(Step(gcd: 0.89f), XaiverMachinistBurstDecision.HoldWeave, "late animation guard");
        Expect(Step(wildfire: false, pending: true), XaiverMachinistBurstDecision.HoldWeave, "do not assume action landed");
        Expect(Step(wildfire: false, pending: false), XaiverMachinistBurstDecision.ContinueNormalWeave, "resume after confirmation timeout");
        Expect(Step(wildfire: false, pending: true, debuff: 7), XaiverMachinistBurstDecision.ActivateHypercharge, "observed Wildfire follow-up");
        Expect(Step(debuff: 6.99f), XaiverMachinistBurstDecision.ContinueNormalWeave, "no paired follow-up on short debuff");
        Expect(Step(overheated: true, debuff: 8), XaiverMachinistBurstDecision.ContinueNormalWeave, "do not restart Overheat");
        Expect(Step(heat: 49), XaiverMachinistBurstDecision.ContinueNormalWeave, "insufficient Heat");
        Expect(Step(hypercharge: false), XaiverMachinistBurstDecision.ContinueNormalWeave, "Hypercharge unavailable");
        Expect(Step(area: true), XaiverMachinistBurstDecision.ContinueNormalWeave, "no Wildfire in group mode");
        Expect(Step(level: 44), XaiverMachinistBurstDecision.ContinueNormalWeave, "Wildfire level sync");
        Expect(Step(gcd: float.PositiveInfinity), XaiverMachinistBurstDecision.HoldWeave, "invalid GCD");
        Expect(Step(debuff: float.NaN), XaiverMachinistBurstDecision.HoldWeave, "invalid duration");
        Expect(Step(heat: 101), XaiverMachinistBurstDecision.HoldWeave, "invalid Heat");

        Expect(Step(heat: 0, free: true, fullMetal: true, hypercharge: false),
            XaiverMachinistBurstDecision.ApplyWildfire, "Wildfire before Full Metal Field");
        Expect(Step(heat: 0, free: true, debuff: 7.5f),
            XaiverMachinistBurstDecision.ActivateHypercharge, "observed free follow-up below 50 Heat");
        Expect(Step(heat: 0, free: true, debuff: 7.5f, hypercharge: false),
            XaiverMachinistBurstDecision.ContinueNormalWeave, "do not enter Overheat until Full Metal Field resolved");
        if (!XaiverMachinistLivePolicy.CanSpendHeat(100, 0, false, true) ||
            XaiverMachinistLivePolicy.CanSpendHeat(100, 49, false, false) ||
            XaiverMachinistLivePolicy.CanSpendHeat(100, 100, true, true) ||
            !XaiverMachinistLivePolicy.CanUseBarrel(66, 20, false, false, false) ||
            XaiverMachinistLivePolicy.CanUseBarrel(65, 20, false, false, false) ||
            XaiverMachinistLivePolicy.CanUseBarrel(100, 20, false, true, false) ||
            XaiverMachinistLivePolicy.CanUseBarrel(100, 20, false, false, true) ||
            !XaiverMachinistLivePolicy.CanUseFullMetal(100, true, false) ||
            XaiverMachinistLivePolicy.CanUseFullMetal(99, true, false) ||
            XaiverMachinistLivePolicy.CanUseFullMetal(100, false, false) ||
            !XaiverMachinistLivePolicy.CanPrepareTool(100, false, false, false, true) ||
            XaiverMachinistLivePolicy.CanPrepareTool(100, false, true, false, true) ||
            XaiverMachinistLivePolicy.CanPrepareTool(100, false, false, true, true) ||
            XaiverMachinistLivePolicy.CanPrepareTool(100, false, false, false, false))
            throw new Exception("MCH live Barrel, Full Metal Field or Reassemble gate regressed.");

        if (XaiverMachinistLivePolicy.PreferAreaFiller(true, 17) ||
            !XaiverMachinistLivePolicy.PreferAreaFiller(true, 18) ||
            XaiverMachinistLivePolicy.PreferAreaFiller(false, 100) ||
            XaiverMachinistLivePolicy.PreferAreaOverheat(true, 51) ||
            !XaiverMachinistLivePolicy.PreferAreaOverheat(true, 52) ||
            XaiverMachinistLivePolicy.PreferAreaOverheat(false, 100) ||
            XaiverMachinistLivePolicy.CanApplyBioblaster(true, 71, false, false) ||
            !XaiverMachinistLivePolicy.CanApplyBioblaster(true, 72, false, false) ||
            XaiverMachinistLivePolicy.CanApplyBioblaster(true, 100, true, false) ||
            XaiverMachinistLivePolicy.CanApplyBioblaster(true, 100, false, true) ||
            XaiverMachinistLivePolicy.CanApplyBioblaster(false, 100, false, false))
            throw new Exception("MCH live group-mode, level-sync, or own DoT gate regressed.");
    }
}

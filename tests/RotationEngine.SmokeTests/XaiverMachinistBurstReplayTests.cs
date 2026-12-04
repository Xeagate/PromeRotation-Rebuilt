using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

/// <summary>Replay of explicit observations, not an emulator or evidence of game casts.</summary>
internal static class XaiverMachinistBurstReplayTests
{
    private sealed record Frame(
        float At, string Label, float? WildfireRecast, XaiverBurstPhase Phase, XaiverMachinistBurstDecision Weave,
        float Gcd = 1.2f, float OwnWildfire = 0, bool WildfireUsable = false, bool Pending = false,
        bool FullMetal = false, bool FreeHeat = false, bool HyperchargeUsable = false, bool Overheated = false,
        float? BarrelRecast = null, bool ShouldPrep = false, bool ShouldUseFullMetal = false, bool HoldHeat = false);

    internal static void Run()
    {
        const XaiverBurstPhase unknown = XaiverBurstPhase.Unknown, building = XaiverBurstPhase.Building,
            preparing = XaiverBurstPhase.Preparing, ready = XaiverBurstPhase.Ready, active = XaiverBurstPhase.Active;
        const XaiverMachinistBurstDecision normal = XaiverMachinistBurstDecision.ContinueNormalWeave,
            hold = XaiverMachinistBurstDecision.HoldWeave, apply = XaiverMachinistBurstDecision.ApplyWildfire,
            hyper = XaiverMachinistBurstDecision.ActivateHypercharge;

        // No frame is mutated after a recommendation. Debuff, proc, action availability and
        // cooldown are supplied independently, including an unconfirmed first submission.
        Frame[] timeline =
        [
            new(0, "first window ready; prepare Barrel", 0, ready, normal, WildfireUsable: true,
                BarrelRecast: 0, ShouldPrep: true),
            new(0.7f, "Barrel proc observed; too early to weave", 0, ready, hold, Gcd: 1.6f,
                WildfireUsable: true, FullMetal: true, FreeHeat: true, ShouldUseFullMetal: true),
            new(1.1f, "Wildfire precedes Full Metal", 0, ready, apply,
                WildfireUsable: true, FullMetal: true, FreeHeat: true, ShouldUseFullMetal: true),
            new(1.25f, "submission did not prove Wildfire landed", 0, ready, hold,
                WildfireUsable: true, FullMetal: true, FreeHeat: true, Pending: true, ShouldUseFullMetal: true),
            new(1.9f, "timeout, target not currently usable", 0, ready, normal,
                FullMetal: true, FreeHeat: true, ShouldUseFullMetal: true),
            new(3.1f, "retry after target usable again", 0, ready, apply,
                WildfireUsable: true, FullMetal: true, FreeHeat: true, ShouldUseFullMetal: true),
            new(3.4f, "own debuff confirmed; Hypercharge not yet usable", 119.7f, active, normal,
                Pending: true, FullMetal: true, FreeHeat: true, OwnWildfire: 9.7f, ShouldUseFullMetal: true),
            new(5.55f, "Full Metal consumed and enough slots remain", 117.55f, active, hyper,
                FreeHeat: true, HyperchargeUsable: true, OwnWildfire: 7.55f),
            new(6.0f, "Overheat independently observed; avoid reentry", 117.1f, active, normal,
                HyperchargeUsable: true, OwnWildfire: 7.1f, Overheated: true),
            new(60, "ordinary cooldown building", 63.1f, building, normal),
            new(116.0f, "second window preparing from actual recast", 7.1f, preparing, normal),
            new(119.1f, "reserve Heat and prepare Barrel as second burst approaches", 4.0f, preparing, normal,
                HyperchargeUsable: true, BarrelRecast: 1, ShouldPrep: true, HoldHeat: true),
            new(120.0f, "nominal two-minute mark does not force ready", 3.1f, preparing, normal,
                FullMetal: true, FreeHeat: true, HoldHeat: true, ShouldUseFullMetal: true),
            new(122.0f, "disabled Wildfire or missing recast does not invent a ready window", null, unknown, normal),
            new(123.1f, "second window actually ready", 0, ready, apply,
                WildfireUsable: true, FullMetal: true, FreeHeat: true, ShouldUseFullMetal: true),
            new(123.3f, "second submission still pending", 119.8f, building, hold,
                Pending: true, FreeHeat: true, HyperchargeUsable: true),
            new(124.1f, "second confirmed window allows follow-up", 119, active, hyper,
                FreeHeat: true, HyperchargeUsable: true, OwnWildfire: 9),
            new(128.0f, "insufficient time for paired follow-up", 115.1f, active, normal,
                FreeHeat: true, HyperchargeUsable: true, OwnWildfire: 5.1f),
        ];

        float previous = -1;
        foreach (var frame in timeline)
        {
            if (frame.At <= previous) throw new Exception("MCH replay timestamps must increase.");
            previous = frame.At;

            var forecast = XaiverBurstWindow.Forecast(frame.WildfireRecast, frame.OwnWildfire);
            var prepare = XaiverMachinistLivePolicy.ShouldPrepareFullMetal(forecast, 100, false,
                barrelEnabled: true, fullMetalReady: frame.FullMetal, overheated: frame.Overheated,
                freeHypercharge: frame.FreeHeat, barrelRecast: frame.BarrelRecast);
            var weave = XaiverMachinistLivePolicy.SelectBurstWeave(false, 100, 50, frame.Overheated, frame.Gcd,
                frame.WildfireUsable, frame.HyperchargeUsable, frame.Pending, frame.OwnWildfire,
                frame.FreeHeat, fullMetalBurstReady: frame.FullMetal && frame.FreeHeat,
                preparingFullMetal: prepare, holdForObservedWindow: frame.HoldHeat);
            var fullMetal = XaiverMachinistLivePolicy.CanUseFullMetal(100, frame.FullMetal, frame.Overheated);
            if (forecast.Phase != frame.Phase || prepare != frame.ShouldPrep || weave != frame.Weave ||
                fullMetal != frame.ShouldUseFullMetal)
                throw new Exception($"MCH replay at t={frame.At:F2}s ({frame.Label}): " +
                    $"expected {frame.Phase}/{frame.ShouldPrep}/{frame.Weave}/{frame.ShouldUseFullMetal}, " +
                    $"got {forecast.Phase}/{prepare}/{weave}/{fullMetal}.");
        }
    }
}

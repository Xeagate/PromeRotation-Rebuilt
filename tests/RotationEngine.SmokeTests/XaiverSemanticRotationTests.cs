using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverSemanticRotationTests
{
    public static void Run()
    {
        IXaiverSemanticRotation rotation = new XaiverMachinistSemanticRotation();
        if (rotation.Job != "MCH" || rotation.Name != "Xaiver MCH")
            throw new Exception("Unexpected semantic rotation identity.");

        var state = new XaiverMachinistState(
            InCombat: true, HasTarget: true, TargetCount: 1,
            GcdReady: true, Heat: 50, Battery: 50,
            OverheatActive: false, SingleTargetOverheatActionReady: false,
            AreaOverheatActionReady: false, WildfireReady: true,
            BurstWindowActive: true, HyperchargeReady: true,
            AutomatonQueenReady: true, ReassembleReady: true,
            DrillReady: true, AirAnchorReady: false, ChainsawReady: false,
            ExcavatorReady: false, FullMetalFieldReady: false,
            ComboAvailable: true, SingleTargetChargeActionReady: false,
            AreaChargeActionReady: false, BarrelStabilizerReady: false,
            AvailableOgcdSlots: 1);

        var single = rotation.Evaluate(state);
        if (single.UseAoE || single.Gcd != XaiverMachinistIntent.UsePreparedTool ||
            single.PreparedTool != XaiverMachinistIntent.UseDrill ||
            single.FirstOffGcd != XaiverMachinistIntent.UseWildfire ||
            single.SecondOffGcd != XaiverMachinistIntent.None ||
            single.Decisions.Count != 3 ||
            single.Decisions[0].Lane != XaiverDecisionLane.Gcd ||
            single.Decisions[1].Lane != XaiverDecisionLane.OffGcd ||
            single.Decisions[2].Selected ||
            single.Decisions.Any(d => string.IsNullOrWhiteSpace(d.Reason)))
            throw new Exception("Single-target semantic contract emitted an invalid result.");

        var aoe = rotation.Evaluate(state with
        {
            TargetCount = 3, OverheatActive = true,
            SingleTargetOverheatActionReady = true,
            AreaOverheatActionReady = true, AvailableOgcdSlots = 0
        });
        if (!aoe.UseAoE || aoe.Gcd != XaiverMachinistIntent.ContinueOverheatArea ||
            aoe.FirstOffGcd != XaiverMachinistIntent.None ||
            aoe.SecondOffGcd != XaiverMachinistIntent.None)
            throw new Exception("AoE/Overheat routing or weave guard failed.");

        var fillerState = state with
        {
            TargetCount = 3,
            DrillReady = false,
            ComboAvailable = false,
            AreaFillerReady = true
        };
        var areaFiller = rotation.Evaluate(fillerState);
        if (!areaFiller.UseAoE || areaFiller.Gcd != XaiverMachinistIntent.UseAreaFiller ||
            areaFiller.Decisions[0].Intent != areaFiller.Gcd || !areaFiller.Decisions[0].Selected)
            throw new Exception("A ready AoE filler did not reach the semantic GCD lane.");

        var fallback = rotation.Evaluate(fillerState with { AreaFillerReady = false, ComboAvailable = true });
        if (fallback.Gcd != XaiverMachinistIntent.ContinueCombo ||
            fallback.Decisions[0].Reason != "Continue the single-target combo.")
            throw new Exception("Unavailable AoE filler did not fall back to the ready single-target combo.");

        if (rotation.Evaluate(fillerState with { AreaFillerReady = false }).Gcd != XaiverMachinistIntent.None ||
            rotation.Evaluate(fillerState with { TargetCount = 1 }).Gcd != XaiverMachinistIntent.None ||
            rotation.Evaluate(fillerState with { GcdReady = false }).Gcd != XaiverMachinistIntent.None)
            throw new Exception("AoE filler bypassed readiness, target mode, or GCD gating.");

        if (rotation.Evaluate(fillerState with { DrillReady = true }).Gcd != XaiverMachinistIntent.UsePreparedTool ||
            rotation.Evaluate(fillerState with { AreaFillerReady = null, ComboAvailable = true }).Gcd != XaiverMachinistIntent.ContinueCombo)
            throw new Exception("AoE filler changed tool priority or legacy filler behavior.");

        var noTarget = rotation.Evaluate(state with { HasTarget = false, TargetCount = 0 });
        if (noTarget.Gcd != XaiverMachinistIntent.None ||
            noTarget.FirstOffGcd != XaiverMachinistIntent.None ||
            noTarget.SecondOffGcd != XaiverMachinistIntent.None)
            throw new Exception("Missing target produced a decision.");

        foreach (var invalid in new[]
        {
            state with { Heat = -1 },
            state with { Heat = 101 },
            state with { Battery = double.PositiveInfinity },
            state with { Battery = -1 },
            state with { Battery = 101 },
            state with { AvailableOgcdSlots = -1 },
            state with { AvailableOgcdSlots = 3 },
            state with { TargetCount = -1 }
        })
        {
            try
            {
                rotation.Evaluate(invalid);
                throw new Exception("Invalid semantic input was accepted.");
            }
            catch (ArgumentOutOfRangeException)
            {
            }
        }

        var idle = rotation.Evaluate(state with { InCombat = false });
        if (idle.Gcd != XaiverMachinistIntent.None ||
            idle.FirstOffGcd != XaiverMachinistIntent.None ||
            idle.Decisions[0].Selected)
            throw new Exception("Combat-unavailable snapshot produced a decision.");

        try
        {
            rotation.Evaluate(state with { Heat = double.NaN });
            throw new Exception("Invalid heat gauge was accepted.");
        }
        catch (ArgumentOutOfRangeException)
        {
        }
    }
}

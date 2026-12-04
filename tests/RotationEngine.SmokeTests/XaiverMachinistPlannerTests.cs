using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverMachinistPlannerTests
{
    public static void Run()
    {
        if (XaiverMachinistGaugeAdvice.ForHeat(100, 49, false) is not null ||
            XaiverMachinistGaugeAdvice.ForHeat(29, 50, false) is not null ||
            XaiverMachinistGaugeAdvice.ForHeat(30, 50, false)?.Contains("Hypercharge") != true ||
            XaiverMachinistGaugeAdvice.ForHeat(67, 100, true)?.Contains("Heat Blast") != true ||
            XaiverMachinistGaugeAdvice.ForHeat(68, 100, true)?.Contains("Blazing Shot") != true ||
            XaiverMachinistGaugeAdvice.ForBattery(100, 49, false) is not null ||
            XaiverMachinistGaugeAdvice.ForBattery(100, 100, true) is not null ||
            XaiverMachinistGaugeAdvice.ForBattery(79, 50, false)?.Contains("Rook Autoturret") != true ||
            XaiverMachinistGaugeAdvice.ForBattery(80, 50, false)?.Contains("Automaton Queen") != true)
            throw new Exception("MCH live gauge advice failed a resource or level boundary.");

        var planner = new XaiverMachinistPlanner();
        var baseline = new XaiverMachinistState(
            true, true, 1, true, 40, 20,
            false, false, false, false, false, false, false, false,
            true, true, true, true, false, true,
            true, true, false);

        var observedChargeState = new XaiverMachinistCooldownState(
            DateTimeOffset.UnixEpoch, 10,
            new[]
            {
                new XaiverMachinistChargeCooldown(XaiverMachinistChargeAction.GaussRound, true, 1, 2, 20),
                new XaiverMachinistChargeCooldown(XaiverMachinistChargeAction.Ricochet, true, 0, 2, 20),
                new XaiverMachinistChargeCooldown(XaiverMachinistChargeAction.DoubleCheck, false, 0, 0, 0),
                new XaiverMachinistChargeCooldown(XaiverMachinistChargeAction.Checkmate, false, 0, 0, 0)
            });
        var integratedChargePlan = planner.EvaluateWithCooldowns(
            baseline with { SingleTargetChargeActionReady = false, AreaChargeActionReady = false },
            observedChargeState,
            new XaiverMachinistOptions(Wildfire: false, SpendChargesFreely: true));
        if (!integratedChargePlan.Success ||
            integratedChargePlan.Plan?.OgcdIntent != XaiverMachinistIntent.UseSingleTargetChargeAction)
            throw new Exception("MCH planner did not consume the observed single-target charge count from the cooldown ledger.");

        var conservativeChargePlan = planner.EvaluateWithCooldowns(
            baseline, observedChargeState,
            new XaiverMachinistOptions(Wildfire: false, SpendChargesFreely: false));
        if (!conservativeChargePlan.Success ||
            conservativeChargePlan.Plan?.OgcdIntent != XaiverMachinistIntent.None)
            throw new Exception("MCH planner spent a partially charged action before its configured charge cap.");

        var atCapChargeState = observedChargeState with
        {
            ChargeActions = observedChargeState.ChargeActions.Select(item =>
                item.Unlocked ? item with { CurrentCharges = item.MaximumCharges, RemainingSeconds = 0 } : item)
                .ToArray()
        };
        var atCapChargePlan = planner.EvaluateWithCooldowns(
            baseline, atCapChargeState,
            new XaiverMachinistOptions(Wildfire: false, SpendChargesFreely: false));
        if (!atCapChargePlan.Success ||
            atCapChargePlan.Plan?.OgcdIntent != XaiverMachinistIntent.UseSingleTargetChargeAction)
            throw new Exception("MCH planner did not use the single-target charge action at its observed charge cap.");

        var areaOnlyChargeState = observedChargeState with
        {
            ChargeActions = observedChargeState.ChargeActions.Select(item => item.Action switch
            {
                XaiverMachinistChargeAction.GaussRound => item with { CurrentCharges = 0 },
                XaiverMachinistChargeAction.Ricochet => item with { CurrentCharges = 1 },
                _ => item
            }).ToArray()
        };
        var integratedAreaPlan = planner.EvaluateWithCooldowns(
            baseline with { SingleTargetChargeActionReady = true, AreaChargeActionReady = false },
            areaOnlyChargeState,
            new XaiverMachinistOptions(Wildfire: false, SpendChargesFreely: true));
        if (!integratedAreaPlan.Success ||
            integratedAreaPlan.Plan?.OgcdIntent != XaiverMachinistIntent.UseAreaChargeAction)
            throw new Exception("MCH planner did not fall back to the observed area charge action.");

        var noAvailableCharges = observedChargeState with
        {
            ChargeActions = observedChargeState.ChargeActions.Select(item =>
                item.Unlocked ? item with { CurrentCharges = 0 } : item).ToArray()
        };
        var noChargePlan = planner.EvaluateWithCooldowns(
            baseline, noAvailableCharges,
            new XaiverMachinistOptions(Wildfire: false, SpendChargesFreely: true));
        if (!noChargePlan.Success || noChargePlan.Plan?.OgcdIntent != XaiverMachinistIntent.None)
            throw new Exception("MCH planner selected a charge action when the cooldown snapshot reported zero charges.");

        var integratedAt = DateTimeOffset.UnixEpoch.AddSeconds(12);
        var integratedResult = planner.EvaluateProjectedWithCooldownsAt(
            baseline with { WildfireReady = true, HyperchargeReady = true, AvailableOgcdSlots = 2 },
            new XaiverMachinistResourceState(40, 20, DateTimeOffset.UnixEpoch, 30),
            new[]
            {
                new XaiverMachinistResourceEvent(31, DateTimeOffset.UnixEpoch.AddSeconds(1),
                    20, 0, "synthetic-verified-heat-gain")
            },
            observedChargeState,
            new[]
            {
                new XaiverMachinistOverheatExecutionEvent(
                    11, DateTimeOffset.UnixEpoch.AddSeconds(1),
                    XaiverMachinistOverheatAction.HeatBlast, 60,
                    XaiverMachinistChargeActionPair.GaussRoundRicochet, true,
                    "synthetic-confirmed-heat-blast", "synthetic-test-source")
            },
            integratedAt,
            new XaiverMachinistBurstWindow(
                DateTimeOffset.UnixEpoch.AddSeconds(10),
                DateTimeOffset.UnixEpoch.AddSeconds(20),
                DateTimeOffset.UnixEpoch.AddSeconds(20)),
            new XaiverMachinistOptions(Wildfire: true, SpendChargesFreely: true));
        if (!integratedResult.Success ||
            integratedResult.ResourceProjection.State.Heat != 60 ||
            integratedResult.CooldownProjection.AppliedEventCount != 1 ||
            integratedResult.Plan?.OgcdIntent != XaiverMachinistIntent.UseWildfire ||
            integratedResult.Plan?.AdditionalOgcdIntent != XaiverMachinistIntent.ActivateHypercharge)
            throw new Exception("MCH planner did not combine resource, cooldown, and burst-window projections at one timestamp.");

        var invalidIntegratedCooldown = planner.EvaluateProjectedWithCooldownsAt(
            baseline,
            new XaiverMachinistResourceState(40, 20, DateTimeOffset.UnixEpoch, 30),
            Array.Empty<XaiverMachinistResourceEvent>(),
            observedChargeState,
            new[]
            {
                new XaiverMachinistOverheatExecutionEvent(
                    11, DateTimeOffset.UnixEpoch.AddSeconds(1),
                    XaiverMachinistOverheatAction.HeatBlast, 60,
                    XaiverMachinistChargeActionPair.GaussRoundRicochet, false,
                    "synthetic-unconfirmed-cast", "synthetic-test-source")
            },
            DateTimeOffset.UnixEpoch.AddSeconds(2),
            null);
        if (invalidIntegratedCooldown.Success || invalidIntegratedCooldown.Plan is not null)
            throw new Exception("Integrated MCH planner did not fail closed on an unconfirmed cooldown event.");

        var single = planner.Evaluate(baseline);
        if (single.UseAoEMode || single.GcdIntent != XaiverMachinistIntent.UseDrill)
            throw new Exception("MCH planner did not choose the default single-target tool intent.");

        var aoe = planner.Evaluate(baseline with { TargetCount = 3 });
        if (!aoe.UseAoEMode)
            throw new Exception("MCH planner did not enable AoE mode at the configured target threshold.");

        var overheat = planner.Evaluate(baseline with { OverheatActive = true, SingleTargetOverheatActionReady = true });
        if (overheat.GcdIntent != XaiverMachinistIntent.ContinueOverheatSingleTarget)
            throw new Exception("MCH planner did not prioritize an active Overheat sequence.");

        var aoeOverheat = planner.Evaluate(baseline with
        {
            TargetCount = 3,
            OverheatActive = true,
            AreaOverheatActionReady = true,
            SingleTargetOverheatActionReady = true
        });
        if (aoeOverheat.GcdIntent != XaiverMachinistIntent.ContinueOverheatArea)
            throw new Exception("MCH planner did not select the area Overheat lane.");

        var syncedOverheat = planner.Evaluate(baseline with
        {
            TargetCount = 3,
            OverheatActive = true,
            SingleTargetOverheatActionReady = true
        });
        if (!syncedOverheat.UseAoEMode ||
            syncedOverheat.GcdIntent != XaiverMachinistIntent.ContinueOverheatSingleTarget)
            throw new Exception("MCH planner did not fall back to the ready single-target Overheat action.");

        var reassemble = planner.Evaluate(baseline with { ReassembleReady = true });
        if (reassemble.GcdIntent != XaiverMachinistIntent.UsePreparedTool ||
            reassemble.PreparedToolIntent != XaiverMachinistIntent.UseDrill)
            throw new Exception("MCH planner did not reserve a ready Reassemble for a ready tool.");

        var reassembleFullMetalOnly = planner.Evaluate(baseline with
        {
            ReassembleReady = true,
            DrillReady = false,
            AirAnchorReady = false,
            ChainsawReady = false,
            ExcavatorReady = false,
            FullMetalFieldReady = true
        });
        if (reassembleFullMetalOnly.GcdIntent != XaiverMachinistIntent.UseFullMetalField ||
            reassembleFullMetalOnly.PreparedToolIntent != XaiverMachinistIntent.None)
            throw new Exception("MCH planner incorrectly treated Full Metal Field as Reassemble-eligible.");

        var wildfire = planner.Evaluate(baseline with { WildfireReady = true, BurstWindowActive = true });
        if (wildfire.OgcdIntent != XaiverMachinistIntent.UseWildfire)
            throw new Exception("MCH planner did not prioritize enabled Wildfire inside the configured burst window.");

        var doubleWeave = planner.Evaluate(baseline with
        {
            WildfireReady = true,
            BurstWindowActive = true,
            BarrelStabilizerReady = true,
            AvailableOgcdSlots = 2
        });
        if (doubleWeave.OgcdIntent != XaiverMachinistIntent.UseWildfire ||
            doubleWeave.AdditionalOgcdIntent != XaiverMachinistIntent.UseBarrelStabilizer)
            throw new Exception("MCH planner did not return two prioritized oGCD intents when two slots were supplied.");

        var singleWeave = planner.Evaluate(baseline with
        {
            WildfireReady = true,
            BurstWindowActive = true,
            BarrelStabilizerReady = true,
            AvailableOgcdSlots = 1
        });
        if (singleWeave.OgcdIntent != XaiverMachinistIntent.UseWildfire ||
            singleWeave.AdditionalOgcdIntent != XaiverMachinistIntent.None ||
            !singleWeave.AdditionalOgcdReason.Contains("Only one legal weave slot"))
            throw new Exception("MCH planner did not explain why a second oGCD was deferred when only one slot was supplied.");

        var fallbackDoubleWeave = planner.Evaluate(baseline with
        {
            WildfireReady = false,
            BarrelStabilizerReady = true,
            HyperchargeReady = true,
            Heat = 60,
            AutomatonQueenReady = true,
            Battery = 60,
            AvailableOgcdSlots = 2
        });
        if (fallbackDoubleWeave.OgcdIntent != XaiverMachinistIntent.UseBarrelStabilizer ||
            fallbackDoubleWeave.AdditionalOgcdIntent != XaiverMachinistIntent.ActivateHypercharge)
            throw new Exception("MCH planner did not preserve oGCD priority when the highest-priority candidate was unavailable.");

        var cappedWeave = planner.Evaluate(baseline with
        {
            WildfireReady = true,
            BurstWindowActive = true,
            BarrelStabilizerReady = true,
            HyperchargeReady = true,
            Heat = 60,
            AutomatonQueenReady = true,
            Battery = 60,
            SingleTargetChargeActionReady = true,
            SingleTargetChargeAtCap = true,
            AreaChargeActionReady = true,
            AreaChargeAtCap = true,
            AvailableOgcdSlots = 2
        });
        if (cappedWeave.OgcdIntent != XaiverMachinistIntent.UseWildfire ||
            cappedWeave.AdditionalOgcdIntent != XaiverMachinistIntent.UseBarrelStabilizer)
            throw new Exception("MCH planner did not cap output at the two highest-priority oGCD candidates.");

        var delayedWildfire = planner.Evaluate(baseline with { WildfireReady = true, BurstWindowActive = false });
        if (delayedWildfire.OgcdIntent == XaiverMachinistIntent.UseWildfire)
            throw new Exception("MCH planner ignored the default burst-alignment policy.");

        var burstStart = DateTimeOffset.UnixEpoch.AddSeconds(10);
        var burstEnd = DateTimeOffset.UnixEpoch.AddSeconds(20);
        var timedWildfire = planner.EvaluateAt(
            baseline with { WildfireReady = true },
            DateTimeOffset.UnixEpoch.AddSeconds(12),
            new XaiverMachinistBurstWindow(burstStart, burstEnd, burstEnd),
            new XaiverMachinistOptions());
        if (timedWildfire.OgcdIntent != XaiverMachinistIntent.UseWildfire)
            throw new Exception("MCH planner did not enable Wildfire inside a valid supplied burst window.");

        var earlyWildfire = planner.EvaluateAt(
            baseline with { WildfireReady = true },
            DateTimeOffset.UnixEpoch.AddSeconds(5),
            new XaiverMachinistBurstWindow(burstStart, burstEnd, burstEnd));
        if (earlyWildfire.OgcdIntent == XaiverMachinistIntent.UseWildfire)
            throw new Exception("MCH planner used Wildfire before the supplied burst window.");

        var targetExpiresEarly = planner.EvaluateAt(
            baseline with { WildfireReady = true },
            DateTimeOffset.UnixEpoch.AddSeconds(12),
            new XaiverMachinistBurstWindow(burstStart, burstEnd, burstEnd.AddTicks(-1)));
        if (targetExpiresEarly.OgcdIntent == XaiverMachinistIntent.UseWildfire)
            throw new Exception("MCH planner ignored target validity ending before the burst window.");

        try
        {
            planner.EvaluateAt(baseline, DateTimeOffset.UnixEpoch,
                new XaiverMachinistBurstWindow(burstEnd, burstStart, burstEnd));
            throw new Exception("MCH planner accepted a malformed burst window.");
        }
        catch (ArgumentException) { }

        var barrelStabilizer = planner.Evaluate(baseline with { BarrelStabilizerReady = true });
        if (barrelStabilizer.OgcdIntent != XaiverMachinistIntent.UseBarrelStabilizer)
            throw new Exception("MCH planner did not use Barrel Stabilizer when its Hypercharged status was absent.");

        var barrelAlreadyActive = planner.Evaluate(baseline with { BarrelStabilizerReady = true, HyperchargedStatusActive = true });
        if (barrelAlreadyActive.OgcdIntent == XaiverMachinistIntent.UseBarrelStabilizer)
            throw new Exception("MCH planner attempted to refresh an already-active Hypercharged status.");

        var ledgerDrivenHypercharge = planner.Evaluate(
            baseline with { HyperchargeReady = true },
            new XaiverMachinistResourceState(60, 20, DateTimeOffset.UnixEpoch, 1),
            new XaiverMachinistOptions(Wildfire: false));
        if (ledgerDrivenHypercharge.OgcdIntent != XaiverMachinistIntent.ActivateHypercharge)
            throw new Exception("MCH planner did not consume Heat from the resource ledger.");

        var projectedPlan = planner.EvaluateProjected(
            baseline with { HyperchargeReady = true },
            new XaiverMachinistResourceState(40, 20, DateTimeOffset.UnixEpoch, 10),
            new[]
            {
                new XaiverMachinistResourceEvent(11, DateTimeOffset.UnixEpoch.AddSeconds(1),
                    20, 0, "synthetic-heat-gain")
            },
            DateTimeOffset.UnixEpoch.AddSeconds(2),
            new XaiverMachinistOptions(Wildfire: false));
        if (!projectedPlan.Success || projectedPlan.Plan?.OgcdIntent != XaiverMachinistIntent.ActivateHypercharge ||
            projectedPlan.Projection.State.Heat != 60)
            throw new Exception("MCH planner did not evaluate against projected Heat.");

        var projectedQueen = planner.EvaluateProjected(
            baseline with { AutomatonQueenReady = true },
            new XaiverMachinistResourceState(40, 20, DateTimeOffset.UnixEpoch, 20),
            new[]
            {
                new XaiverMachinistResourceEvent(21, DateTimeOffset.UnixEpoch.AddSeconds(1),
                    0, 40, "synthetic-battery-gain")
            },
            DateTimeOffset.UnixEpoch.AddSeconds(2),
            new XaiverMachinistOptions(Wildfire: false, Overheat: false));
        if (!projectedQueen.Success ||
            projectedQueen.Plan?.OgcdIntent != XaiverMachinistIntent.DeployAutomatonQueen ||
            projectedQueen.Projection.State.Battery != 60)
            throw new Exception("MCH planner did not evaluate Queen deployment against projected Battery.");

        var projectedTimedWildfire = planner.EvaluateProjectedAt(
            baseline with { WildfireReady = true, HyperchargeReady = true, AvailableOgcdSlots = 2 },
            new XaiverMachinistResourceState(40, 20, DateTimeOffset.UnixEpoch, 30),
            new[]
            {
                new XaiverMachinistResourceEvent(31, DateTimeOffset.UnixEpoch.AddSeconds(1),
                    20, 0, "synthetic-heat-gain")
            },
            DateTimeOffset.UnixEpoch.AddSeconds(12),
            new XaiverMachinistBurstWindow(
                DateTimeOffset.UnixEpoch.AddSeconds(10),
                DateTimeOffset.UnixEpoch.AddSeconds(20),
                DateTimeOffset.UnixEpoch.AddSeconds(20)),
            new XaiverMachinistOptions(Wildfire: true));
        if (!projectedTimedWildfire.Success ||
            projectedTimedWildfire.Plan?.OgcdIntent != XaiverMachinistIntent.UseWildfire ||
            projectedTimedWildfire.Plan?.AdditionalOgcdIntent != XaiverMachinistIntent.ActivateHypercharge ||
            projectedTimedWildfire.Projection.State.Heat != 60)
            throw new Exception("MCH planner did not combine projected resources with the active Wildfire window.");

        var projectedTimedWildfireOutsideWindow = planner.EvaluateProjectedAt(
            baseline with { WildfireReady = true },
            new XaiverMachinistResourceState(40, 20, DateTimeOffset.UnixEpoch, 40),
            Array.Empty<XaiverMachinistResourceEvent>(),
            DateTimeOffset.UnixEpoch.AddSeconds(5),
            new XaiverMachinistBurstWindow(
                DateTimeOffset.UnixEpoch.AddSeconds(10),
                DateTimeOffset.UnixEpoch.AddSeconds(20),
                DateTimeOffset.UnixEpoch.AddSeconds(20)));
        if (!projectedTimedWildfireOutsideWindow.Success ||
            projectedTimedWildfireOutsideWindow.Plan?.OgcdIntent == XaiverMachinistIntent.UseWildfire)
            throw new Exception("MCH projected planner ignored the time gate for Wildfire.");

        var projectedWildfireWithShortTargetLife = planner.EvaluateProjectedAt(
            baseline with { WildfireReady = true },
            new XaiverMachinistResourceState(40, 20, DateTimeOffset.UnixEpoch, 50),
            Array.Empty<XaiverMachinistResourceEvent>(),
            DateTimeOffset.UnixEpoch.AddSeconds(12),
            new XaiverMachinistBurstWindow(
                DateTimeOffset.UnixEpoch.AddSeconds(10),
                DateTimeOffset.UnixEpoch.AddSeconds(20),
                DateTimeOffset.UnixEpoch.AddSeconds(19)));
        if (!projectedWildfireWithShortTargetLife.Success ||
            projectedWildfireWithShortTargetLife.Plan?.OgcdIntent == XaiverMachinistIntent.UseWildfire)
            throw new Exception("MCH projected planner ignored target lifetime when aligning Wildfire.");

        var rejectedProjectedTimedPlan = planner.EvaluateProjectedAt(
            baseline with { WildfireReady = true, HyperchargeReady = true },
            new XaiverMachinistResourceState(40, 20, DateTimeOffset.UnixEpoch, 60),
            new[]
            {
                new XaiverMachinistResourceEvent(61, DateTimeOffset.UnixEpoch.AddSeconds(1),
                    100, 0, "synthetic-invalid-heat-gain")
            },
            DateTimeOffset.UnixEpoch.AddSeconds(12),
            new XaiverMachinistBurstWindow(
                DateTimeOffset.UnixEpoch.AddSeconds(10),
                DateTimeOffset.UnixEpoch.AddSeconds(20),
                DateTimeOffset.UnixEpoch.AddSeconds(20)));
        if (rejectedProjectedTimedPlan.Success || rejectedProjectedTimedPlan.Plan is not null)
            throw new Exception("MCH time-aware planner did not fail closed on invalid projected resources.");

        var rejectedProjectedPlan = planner.EvaluateProjected(
            baseline with { HyperchargeReady = true },
            new XaiverMachinistResourceState(40, 20, DateTimeOffset.UnixEpoch, 10),
            new[]
            {
                new XaiverMachinistResourceEvent(11, DateTimeOffset.UnixEpoch.AddSeconds(1),
                    100, 0, "synthetic-overcap")
            },
            DateTimeOffset.UnixEpoch.AddSeconds(2),
            new XaiverMachinistOptions(Wildfire: false));
        if (rejectedProjectedPlan.Success || rejectedProjectedPlan.Plan is not null ||
            rejectedProjectedPlan.Projection.RejectionStatus != XaiverResourceUpdateStatus.RejectedOutOfRange)
            throw new Exception("MCH planner did not fail closed on an invalid resource projection.");

        var hypercharge = planner.Evaluate(baseline with
        {
            Heat = 60,
            HyperchargeReady = true
        }, new XaiverMachinistOptions(Wildfire: false));
        if (hypercharge.OgcdIntent != XaiverMachinistIntent.ActivateHypercharge)
            throw new Exception("MCH planner did not activate Hypercharge above its configured heat threshold.");

        var overheatNoRestart = planner.Evaluate(baseline with { OverheatActive = true, HyperchargeReady = true, Heat = 95 }, new XaiverMachinistOptions(Wildfire: false));
        if (overheatNoRestart.OgcdIntent == XaiverMachinistIntent.ActivateHypercharge)
            throw new Exception("MCH planner attempted to restart Hypercharge while already overheated.");

        var highHeat = planner.Evaluate(baseline with { Heat = 95, HyperchargeReady = true }, new XaiverMachinistOptions(Wildfire: false));
        if (highHeat.OgcdIntent != XaiverMachinistIntent.ActivateHypercharge)
            throw new Exception("MCH planner failed to spend Hypercharge to avoid a high-heat overcap.");

        var queen = planner.Evaluate(baseline with
        {
            Battery = 60,
            AutomatonQueenReady = true
        }, new XaiverMachinistOptions(Wildfire: false, Overheat: false));
        if (queen.OgcdIntent != XaiverMachinistIntent.DeployAutomatonQueen)
            throw new Exception("MCH planner did not deploy the Queen above its configured battery threshold.");

        var lowThresholds = new XaiverMachinistOptions(
            HyperchargeHeatThreshold: 10, QueenBatteryThreshold: 10);
        var belowCosts = baseline with
        {
            Heat = 49,
            Battery = 49,
            HyperchargeReady = true,
            AutomatonQueenReady = true,
            AvailableOgcdSlots = 2
        };
        if (planner.Evaluate(belowCosts, lowThresholds).OgcdIntent != XaiverMachinistIntent.None)
            throw new Exception("MCH planner selected a gauge spender below its resource cost.");

        var atCosts = planner.Evaluate(belowCosts with { Heat = 50, Battery = 50 }, lowThresholds);
        if (atCosts.OgcdIntent != XaiverMachinistIntent.ActivateHypercharge ||
            atCosts.AdditionalOgcdIntent != XaiverMachinistIntent.DeployAutomatonQueen)
            throw new Exception("MCH planner did not allow both gauge spenders at their exact costs.");

        var highThresholds = lowThresholds with { HyperchargeHeatThreshold = 70, QueenBatteryThreshold = 80 };
        if (planner.Evaluate(belowCosts with { Heat = 69, Battery = 79 }, highThresholds).OgcdIntent != XaiverMachinistIntent.None)
            throw new Exception("MCH planner ignored configured thresholds above the resource costs.");

        var highBattery = planner.Evaluate(baseline with { Battery = 95, AutomatonQueenReady = true }, new XaiverMachinistOptions(Wildfire: false, Overheat: false));
        if (highBattery.OgcdIntent != XaiverMachinistIntent.DeployAutomatonQueen)
            throw new Exception("MCH planner failed to deploy the Queen to avoid a high-battery overcap.");

        var chargeReserve = planner.Evaluate(baseline with
        {
            BarrelStabilizerReady = false,
            SingleTargetChargeActionReady = true
        });
        if (chargeReserve.OgcdIntent == XaiverMachinistIntent.UseSingleTargetChargeAction)
            throw new Exception("MCH planner spent a charge before reaching its reserve policy threshold.");

        var chargeAtCap = planner.Evaluate(baseline with
        {
            BarrelStabilizerReady = false,
            SingleTargetChargeActionReady = true,
            SingleTargetChargeAtCap = true
        });
        if (chargeAtCap.OgcdIntent != XaiverMachinistIntent.UseSingleTargetChargeAction)
            throw new Exception("MCH planner did not spend the single-target charge action at its charge cap.");

        var freeCharge = planner.Evaluate(baseline with
        {
            BarrelStabilizerReady = false,
            SingleTargetChargeActionReady = true
        }, new XaiverMachinistOptions(SpendChargesFreely: true));
        if (freeCharge.OgcdIntent != XaiverMachinistIntent.UseSingleTargetChargeAction)
            throw new Exception("MCH planner did not honor the free-charge-spending option for the single-target charge lane.");

        var noTarget = planner.Evaluate(baseline with { HasTarget = false, WildfireReady = true });
        if (noTarget.GcdIntent != XaiverMachinistIntent.None ||
            noTarget.OgcdIntent != XaiverMachinistIntent.None)
            throw new Exception("MCH planner attempted to use combat actions without a target.");

        var noGcd = planner.Evaluate(baseline with { GcdReady = false });
        if (noGcd.GcdIntent != XaiverMachinistIntent.None)
            throw new Exception("MCH planner selected a GCD action while the GCD was unavailable.");

        var noWeave = planner.Evaluate(baseline with
        {
            WildfireReady = true,
            BurstWindowActive = true,
            AvailableOgcdSlots = 0
        });
        if (noWeave.OgcdIntent != XaiverMachinistIntent.None ||
            !noWeave.OgcdReason.Contains("No legal off-global-cooldown weave slot"))
            throw new Exception("MCH planner selected an oGCD without a host-provided legal weave slot.");

        try
        {
            planner.Evaluate(baseline with { AvailableOgcdSlots = 3 });
            throw new Exception("MCH planner accepted an impossible oGCD weave-slot count.");
        }
        catch (ArgumentOutOfRangeException) { }

        try
        {
            planner.Evaluate(baseline with { Heat = double.NaN });
            throw new Exception("MCH planner accepted a non-finite Heat gauge.");
        }
        catch (ArgumentOutOfRangeException) { }

        try
        {
            planner.Evaluate(baseline, new XaiverMachinistOptions(AoETargetThreshold: 0));
            throw new Exception("MCH planner accepted an invalid AoE threshold.");
        }
        catch (ArgumentOutOfRangeException) { }
    }
}

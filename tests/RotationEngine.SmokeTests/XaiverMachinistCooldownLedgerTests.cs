using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverMachinistCooldownLedgerTests
{
    public static void Run()
    {
        var t0 = DateTimeOffset.UnixEpoch;
        var initial = CreateState(t0, 10, 20, 15, 30);

        var level35Readiness = XaiverMachinistCooldownLedger.ReadChargeReadiness(
            CreateState(t0, 10, 0, 0, 0, ricochetUnlocked: false));
        Assert(level35Readiness.Success && level35Readiness.SingleTargetReady &&
               !level35Readiness.AreaReady,
            "Level 35 charge readiness did not expose Gauss Round without locked Ricochet.");

        var level74ThreeChargeState = CreateState(t0, 0, 0, 0, 0, maximumCharges: 3);
        var level74Readiness = XaiverMachinistCooldownLedger.ReadChargeReadiness(level74ThreeChargeState);
        Assert(level74Readiness.Success && level74Readiness.SingleTargetAtCap &&
               level74Readiness.AreaAtCap &&
               Get(level74ThreeChargeState, XaiverMachinistChargeAction.GaussRound).MaximumCharges == 3 &&
               Get(level74ThreeChargeState, XaiverMachinistChargeAction.Ricochet).MaximumCharges == 3,
            "Level 74 charge readiness did not preserve the trait's third charge.");

        var level92Readiness = XaiverMachinistCooldownLedger.ReadChargeReadiness(
            CreateState(t0, 0, 0, 20, 20,
                activePair: XaiverMachinistChargeActionPair.DoubleCheckCheckmate,
                maximumCharges: 3));
        Assert(level92Readiness.Success && level92Readiness.SingleTargetReady &&
               level92Readiness.AreaReady && !level92Readiness.SingleTargetAtCap &&
               !level92Readiness.AreaAtCap,
            "Level 92 charge readiness did not map Double Check/Checkmate or preserve charge-cap state.");

        var ambiguous = CreateState(t0, 10, 20, 10, 20) with
        {
            ChargeActions = CreateState(t0, 10, 20, 10, 20).ChargeActions
                .Select(item => item.Action == XaiverMachinistChargeAction.DoubleCheck
                    ? item with { Unlocked = true, MaximumCharges = 2, CurrentCharges = 1, RemainingSeconds = 10 }
                    : item)
                .ToArray()
        };
        var rejectedAmbiguous = XaiverMachinistCooldownLedger.ReadChargeReadiness(ambiguous);
        Assert(!rejectedAmbiguous.Success,
            "Cooldown readiness accepted both old and upgraded single-target charge actions as unlocked.");


        var heatBlast = new XaiverMachinistOverheatExecutionEvent(
            11, t0.AddSeconds(1), XaiverMachinistOverheatAction.HeatBlast, 60,
            XaiverMachinistChargeActionPair.GaussRoundRicochet, true,
            "synthetic-confirmed-cast-1", "synthetic-test-source");
        var level35 = CreateState(t0, 10, 0, 0, 0, ricochetUnlocked: false);
        var heatBlastAt35 = heatBlast with
        {
            Sequence = 11,
            EffectiveLevel = 35,
            EvidenceId = "synthetic-level35-cast"
        };
        var applied35 = XaiverMachinistCooldownLedger.ApplyExecution(level35, heatBlastAt35);
        Assert(applied35.Accepted &&
               Get(applied35.State, XaiverMachinistChargeAction.GaussRound).RemainingSeconds == 0 &&
               !Get(applied35.State, XaiverMachinistChargeAction.Ricochet).Unlocked,
            "Level 35 Heat Blast did not reduce the unlocked Gauss Round timer while leaving locked Ricochet unavailable.");

        var inconsistentLevel35 = CreateState(t0, 10, 20, 0, 0);
        var rejectedInconsistent35 = XaiverMachinistCooldownLedger.ApplyExecution(
            inconsistentLevel35, heatBlastAt35);
        Assert(rejectedInconsistent35.Status == XaiverCooldownUpdateStatus.RejectedLevelMapping &&
               rejectedInconsistent35.State == inconsistentLevel35,
            "Level 35 snapshot incorrectly exposed Ricochet despite its level-50 unlock.");

        var applied = XaiverMachinistCooldownLedger.ApplyExecution(initial, heatBlast);
        Assert(applied.Accepted &&
               Get(applied.State, XaiverMachinistChargeAction.GaussRound).RemainingSeconds == 0 &&
               Get(applied.State, XaiverMachinistChargeAction.Ricochet).RemainingSeconds == 4 &&
               Get(applied.State, XaiverMachinistChargeAction.DoubleCheck).RemainingSeconds == 0 &&
               Get(applied.State, XaiverMachinistChargeAction.Checkmate).RemainingSeconds == 0 &&
               !Get(applied.State, XaiverMachinistChargeAction.DoubleCheck).Unlocked &&
               !Get(applied.State, XaiverMachinistChargeAction.Checkmate).Unlocked,
            "Heat Blast did not reduce only the unlocked single-target pair while preserving locked upgraded actions.");

        var level68 = CreateState(t0, 20, 20, 0, 0, includeHighLevelPair: false);
        var blazingAt68 = heatBlast with
        {
            Sequence = 21,
            ExecutedAction = XaiverMachinistOverheatAction.BlazingShot,
            EffectiveLevel = 68,
            OccurredAt = t0.AddSeconds(1),
            EvidenceId = "synthetic-level68-cast",
            ActiveChargePair = XaiverMachinistChargeActionPair.None
        };
        var applied68 = XaiverMachinistCooldownLedger.ApplyExecution(level68, blazingAt68);
        Assert(applied68.Accepted &&
               Get(applied68.State, XaiverMachinistChargeAction.GaussRound).RemainingSeconds == 19 &&
               Get(applied68.State, XaiverMachinistChargeAction.Ricochet).RemainingSeconds == 19,
            "Level 68-91 Blazing Shot incorrectly reduced charge actions that are not yet unlocked.");

        var level92 = CreateState(t0, 0, 0, 20, 20,
            activePair: XaiverMachinistChargeActionPair.DoubleCheckCheckmate, maximumCharges: 3);
        var blazingAt92 = heatBlast with
        {
            Sequence = 11,
            ExecutedAction = XaiverMachinistOverheatAction.BlazingShot,
            EffectiveLevel = 92,
            ActiveChargePair = XaiverMachinistChargeActionPair.DoubleCheckCheckmate,
            EvidenceId = "synthetic-level92-cast"
        };
        var applied92 = XaiverMachinistCooldownLedger.ApplyExecution(level92, blazingAt92);
        Assert(applied92.Accepted &&
               Get(applied92.State, XaiverMachinistChargeAction.DoubleCheck).RemainingSeconds == 4 &&
               Get(applied92.State, XaiverMachinistChargeAction.Checkmate).RemainingSeconds == 4,
            "Level 92 Blazing Shot did not reduce the Double Check/Checkmate pair.");

        var authoritative = CreateState(t0.AddSeconds(2), 5, 6, 0, 0);
        var reconciled = XaiverMachinistCooldownLedger.Reconcile(applied.State,
            authoritative with { Sequence = 13 });
        Assert(reconciled.Status == XaiverCooldownUpdateStatus.Reconciled &&
               reconciled.State == (authoritative with { Sequence = 13 }),
            "Newer authoritative cooldown snapshot did not replace the projection.");

        var staleTimestampSnapshot = XaiverMachinistCooldownLedger.Reconcile(
            applied.State, authoritative with { Sequence = 14, ObservedAt = t0 });
        Assert(staleTimestampSnapshot.Status == XaiverCooldownUpdateStatus.RejectedStaleTimestamp &&
               staleTimestampSnapshot.State == applied.State,
            "Older authoritative cooldown timestamp overwrote the current projection.");

        var invalidCap = CreateState(t0, 1, 1, 0, 0, maximumCharges: 4);
        var rejectedCap = XaiverMachinistCooldownLedger.ApplyExecution(invalidCap, heatBlast);
        Assert(rejectedCap.Status == XaiverCooldownUpdateStatus.RejectedInvalidValue &&
               rejectedCap.State == invalidCap,
            "Cooldown ledger accepted a charge cap outside the verified 0-3 range.");

        var staleSnapshot = XaiverMachinistCooldownLedger.Reconcile(applied.State, initial);
        Assert(staleSnapshot.Status == XaiverCooldownUpdateStatus.RejectedStaleSequence &&
               staleSnapshot.State == applied.State,
            "Stale authoritative cooldown snapshot overwrote the current projection.");

        var unconfirmed = heatBlast with { Sequence = 12, ExecutionConfirmed = false };
        var rejectedUnconfirmed = XaiverMachinistCooldownLedger.ApplyExecution(applied.State, unconfirmed);
        Assert(rejectedUnconfirmed.Status == XaiverCooldownUpdateStatus.RejectedUnconfirmedExecution &&
               rejectedUnconfirmed.State == applied.State,
            "Unconfirmed/proposed Overheat action changed cooldown state.");

        var invalidLevelMap = blazingAt92 with
        {
            Sequence = 11,
            EffectiveLevel = 91,
            ActiveChargePair = XaiverMachinistChargeActionPair.DoubleCheckCheckmate
        };

        var autoCrossbow = heatBlast with
        {
            Sequence = 12,
            ExecutedAction = XaiverMachinistOverheatAction.AutoCrossbow,
            EffectiveLevel = 60,
            EvidenceId = "synthetic-auto-crossbow-cast"
        };
        var rejectedAreaReduction = XaiverMachinistCooldownLedger.ApplyExecution(level92, autoCrossbow);
        Assert(rejectedAreaReduction.Status == XaiverCooldownUpdateStatus.RejectedLevelMapping &&
               rejectedAreaReduction.State == level92,
            "Auto Crossbow incorrectly triggered the single-target charge-recast reduction.");
        var rejectedMapping = XaiverMachinistCooldownLedger.ApplyExecution(level92, invalidLevelMap);
        Assert(rejectedMapping.Status == XaiverCooldownUpdateStatus.RejectedLevelMapping &&
               rejectedMapping.State == level92,
            "Level-incompatible action/charge mapping was accepted.");

        var duplicate = XaiverMachinistCooldownLedger.ApplyExecution(applied.State,
            heatBlast with { Sequence = 11, OccurredAt = t0.AddSeconds(2) });
        Assert(duplicate.Status == XaiverCooldownUpdateStatus.RejectedStaleSequence &&
               duplicate.State == applied.State,
            "Duplicate execution event changed cooldown state.");

        var stale = XaiverMachinistCooldownLedger.ApplyExecution(applied.State,
            heatBlast with { Sequence = 12, OccurredAt = t0 });
        Assert(stale.Status == XaiverCooldownUpdateStatus.RejectedStaleTimestamp &&
               stale.State == applied.State,
            "Stale execution timestamp changed cooldown state.");

        var fullCharges = CreateState(t0, 0, 0, 0, 0);
        var fullChargeResult = XaiverMachinistCooldownLedger.ApplyExecution(fullCharges,
            heatBlast with { Sequence = 11, OccurredAt = t0 });
        Assert(fullChargeResult.Accepted &&
               Get(fullChargeResult.State, XaiverMachinistChargeAction.GaussRound).RemainingSeconds == 0 &&
               Get(fullChargeResult.State, XaiverMachinistChargeAction.Ricochet).RemainingSeconds == 0,
            "A fully charged action acquired a negative or synthetic cooldown.");

        var projectionStart = CreateState(t0, 30, 30, 0, 0, includeHighLevelPair: false);
        var projected = XaiverMachinistCooldownLedger.Project(
            projectionStart,
            new[]
            {
                heatBlast with { Sequence = 11, OccurredAt = t0.AddSeconds(1) },
                heatBlast with { Sequence = 12, OccurredAt = t0.AddSeconds(2), EvidenceId = "synthetic-confirmed-cast-2" }
            },
            t0.AddSeconds(5));
        Assert(projected.Success && projected.AppliedEventCount == 2 &&
               Get(projected.State, XaiverMachinistChargeAction.GaussRound).RemainingSeconds == 0 &&
               Get(projected.State, XaiverMachinistChargeAction.Ricochet).RemainingSeconds == 0,
            "Cooldown projection did not apply ordered events and advance timers to the horizon.");

        var invalidProjection = XaiverMachinistCooldownLedger.Project(
            projectionStart,
            new[]
            {
                heatBlast with { Sequence = 11, OccurredAt = t0.AddSeconds(1) },
                heatBlast with { Sequence = 12, OccurredAt = t0.AddSeconds(2), ExecutionConfirmed = false }
            },
            t0.AddSeconds(3));
        Assert(!invalidProjection.Success && invalidProjection.AppliedEventCount == 0 &&
               invalidProjection.State == projectionStart &&
               invalidProjection.RejectionStatus == XaiverCooldownUpdateStatus.RejectedUnconfirmedExecution,
            "Invalid cooldown projection was not rolled back atomically.");

        var noInferredChargeRecovery = XaiverMachinistCooldownLedger.Project(
            CreateState(t0, 20, 20, 0, 0, includeHighLevelPair: false),
            Array.Empty<XaiverMachinistOverheatExecutionEvent>(),
            t0.AddMinutes(2));
        Assert(noInferredChargeRecovery.Success &&
               Get(noInferredChargeRecovery.State, XaiverMachinistChargeAction.GaussRound).RemainingSeconds == 0 &&
               Get(noInferredChargeRecovery.State, XaiverMachinistChargeAction.GaussRound).CurrentCharges == 1,
            "Cooldown projection invented a recovered charge without an authoritative charge-count event.");

        var futureOutOfOrder = XaiverMachinistCooldownLedger.Project(
            initial,
            new[]
            {
                heatBlast with { Sequence = 13, OccurredAt = t0.AddSeconds(10) },
                heatBlast with { Sequence = 12, OccurredAt = t0.AddSeconds(2) }
            },
            t0.AddSeconds(3));
        Assert(!futureOutOfOrder.Success &&
               futureOutOfOrder.RejectionStatus == XaiverCooldownUpdateStatus.RejectedStaleSequence,
            "Projection ignored invalid sequence order because the first event was beyond the horizon.");
    }

    private static XaiverMachinistCooldownState CreateState(
        DateTimeOffset at, double gauss, double ricochet, double doubleCheck, double checkmate,
        bool includeHighLevelPair = true,
        bool ricochetUnlocked = true,
        XaiverMachinistChargeActionPair activePair = XaiverMachinistChargeActionPair.GaussRoundRicochet,
        int maximumCharges = 2)
    {
        var gaussUnlocked = activePair == XaiverMachinistChargeActionPair.GaussRoundRicochet;
        var areaChargeUnlocked = gaussUnlocked && ricochetUnlocked;
        var advancedUnlocked = activePair == XaiverMachinistChargeActionPair.DoubleCheckCheckmate && includeHighLevelPair;
        var actions = new[]
        {
            new XaiverMachinistChargeCooldown(XaiverMachinistChargeAction.GaussRound,
                gaussUnlocked, gaussUnlocked ? (gauss == 0 ? maximumCharges : maximumCharges - 1) : 0,
                gaussUnlocked ? maximumCharges : 0, gaussUnlocked ? gauss : 0),
            new XaiverMachinistChargeCooldown(XaiverMachinistChargeAction.Ricochet,
                areaChargeUnlocked, areaChargeUnlocked ? (ricochet == 0 ? maximumCharges : maximumCharges - 1) : 0,
                areaChargeUnlocked ? maximumCharges : 0, areaChargeUnlocked ? ricochet : 0),
            new XaiverMachinistChargeCooldown(XaiverMachinistChargeAction.DoubleCheck,
                advancedUnlocked, advancedUnlocked ? (doubleCheck == 0 ? maximumCharges : maximumCharges - 1) : 0,
                advancedUnlocked ? maximumCharges : 0, advancedUnlocked ? doubleCheck : 0),
            new XaiverMachinistChargeCooldown(XaiverMachinistChargeAction.Checkmate,
                advancedUnlocked, advancedUnlocked ? (checkmate == 0 ? maximumCharges : maximumCharges - 1) : 0,
                advancedUnlocked ? maximumCharges : 0, advancedUnlocked ? checkmate : 0)
        };
        return new(at, 10, actions);
    }

    private static XaiverMachinistChargeCooldown Get(
        XaiverMachinistCooldownState state, XaiverMachinistChargeAction action) =>
        state.ChargeActions.Single(item => item.Action == action);

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

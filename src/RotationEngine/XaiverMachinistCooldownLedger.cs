namespace PromeRotation.Rebuilt.Engine;

/// <summary>Level-adjusted Machinist Overheat action family.</summary>
public enum XaiverMachinistOverheatAction
{
    HeatBlast,
    BlazingShot,
    AutoCrossbow
}

/// <summary>Level-adjusted Machinist charge-action family.</summary>
public enum XaiverMachinistChargeAction
{
    GaussRound,
    Ricochet,
    DoubleCheck,
    Checkmate
}

/// <summary>Verified charge-action pair active at the event's effective level.</summary>
public enum XaiverMachinistChargeActionPair
{
    None,
    GaussRoundRicochet,
    DoubleCheckCheckmate
}

/// <summary>
/// One host-observed charge cooldown. RemainingSeconds describes the next
/// charge's recast only; this model does not guess a multi-charge queue.
/// </summary>
public sealed record XaiverMachinistChargeCooldown(
    XaiverMachinistChargeAction Action,
    bool Unlocked,
    int CurrentCharges,
    int MaximumCharges,
    double RemainingSeconds);

/// <summary>
/// Immutable snapshot of the four MCH charge-action cooldown families.
/// The host adapter must provide level-adjusted unlock and charge observations.
/// </summary>
public sealed record XaiverMachinistCooldownState(
    DateTimeOffset ObservedAt,
    long Sequence,
    IReadOnlyList<XaiverMachinistChargeCooldown> ChargeActions);

/// <summary>
/// Confirmed execution event from an independently approved observation
/// source. This is not emitted by the semantic planner or a proposed action.
/// </summary>
public sealed record XaiverMachinistOverheatExecutionEvent(
    long Sequence,
    DateTimeOffset OccurredAt,
    XaiverMachinistOverheatAction ExecutedAction,
    int EffectiveLevel,
    XaiverMachinistChargeActionPair ActiveChargePair,
    bool ExecutionConfirmed,
    string EvidenceId,
    string Source);

public enum XaiverCooldownUpdateStatus
{
    Applied,
    Reconciled,
    RejectedStaleSequence,
    RejectedStaleTimestamp,
    RejectedInvalidValue,
    RejectedLevelMapping,
    RejectedUnconfirmedExecution
}

public sealed record XaiverCooldownUpdateResult(
    XaiverCooldownUpdateStatus Status,
    XaiverMachinistCooldownState State,
    string Reason)
{
    public bool Accepted => Status is XaiverCooldownUpdateStatus.Applied or XaiverCooldownUpdateStatus.Reconciled;
}

public sealed record XaiverMachinistCooldownProjectionResult(
    bool Success,
    XaiverMachinistCooldownState State,
    int AppliedEventCount,
    XaiverCooldownUpdateStatus? RejectionStatus,
    string Reason);

/// <summary>
/// Charge availability derived from one authoritative level-adjusted cooldown
/// snapshot. Ready means at least one observed charge is currently available;
/// at-cap is kept separate for conservative charge-spending policy.
/// </summary>
public sealed record XaiverMachinistChargeReadiness(
    bool Success,
    bool SingleTargetReady,
    bool AreaReady,
    bool SingleTargetAtCap,
    bool AreaAtCap,
    string Reason);


/// <summary>
/// Deterministic, host-neutral reducer for the official MCH Overheat charge
/// recast reduction. It accepts only confirmed execution events and explicit
/// host cooldown observations. It does not read game memory, infer casts,
/// submit actions, or synthesize charge counts.
/// </summary>
public static class XaiverMachinistCooldownLedger
{
    public const double OverheatChargeRecastReductionSeconds = 15;

    public static XaiverMachinistChargeReadiness ReadChargeReadiness(
        XaiverMachinistCooldownState snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (!IsValidState(snapshot))
            return new(false, false, false, false, false,
                "Cooldown snapshot is invalid.");

        var actions = snapshot.ChargeActions.ToDictionary(item => item.Action);
        var hasGauss = actions[XaiverMachinistChargeAction.GaussRound].Unlocked;
        var hasRicochet = actions[XaiverMachinistChargeAction.Ricochet].Unlocked;
        var hasDoubleCheck = actions[XaiverMachinistChargeAction.DoubleCheck].Unlocked;
        var hasCheckmate = actions[XaiverMachinistChargeAction.Checkmate].Unlocked;

        if (hasGauss == hasDoubleCheck ||
            hasGauss && hasCheckmate ||
            hasDoubleCheck && (!hasCheckmate || hasRicochet) ||
            !hasGauss && hasRicochet)
            return new(false, false, false, false, false,
                "Cooldown snapshot does not identify one consistent level-adjusted charge-action pair.");

        var single = actions[hasGauss
            ? XaiverMachinistChargeAction.GaussRound
            : XaiverMachinistChargeAction.DoubleCheck];
        var areaUnlocked = hasGauss ? hasRicochet : hasCheckmate;
        var area = actions[hasGauss
            ? XaiverMachinistChargeAction.Ricochet
            : XaiverMachinistChargeAction.Checkmate];

        return new(true,
            single.CurrentCharges > 0,
            areaUnlocked && area.CurrentCharges > 0,
            single.CurrentCharges == single.MaximumCharges,
            areaUnlocked && area.CurrentCharges == area.MaximumCharges,
            "Charge availability derived from the authoritative level-adjusted cooldown snapshot.");
    }

    public static XaiverCooldownUpdateResult ApplyExecution(
        XaiverMachinistCooldownState current,
        XaiverMachinistOverheatExecutionEvent execution)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(execution);

        if (!IsValidState(current) ||
            execution.Sequence < 0 ||
            string.IsNullOrWhiteSpace(execution.EvidenceId) ||
            string.IsNullOrWhiteSpace(execution.Source))
            return Reject(XaiverCooldownUpdateStatus.RejectedInvalidValue, current,
                "Cooldown snapshot or execution evidence metadata is invalid.");

        if (execution.Sequence <= current.Sequence)
            return Reject(XaiverCooldownUpdateStatus.RejectedStaleSequence, current,
                "Execution sequence must be newer than the cooldown snapshot.");

        if (execution.OccurredAt < current.ObservedAt)
            return Reject(XaiverCooldownUpdateStatus.RejectedStaleTimestamp, current,
                "Execution timestamp cannot precede the cooldown snapshot.");

        if (!execution.ExecutionConfirmed)
            return Reject(XaiverCooldownUpdateStatus.RejectedUnconfirmedExecution, current,
                "A proposed or unconfirmed action cannot reduce charge recast.");

        if (!HasValidLevelMapping(execution))
            return Reject(XaiverCooldownUpdateStatus.RejectedLevelMapping, current,
                "Overheat action, effective level, and active charge-action pair do not match the verified Global level mapping.");

        var elapsed = (execution.OccurredAt - current.ObservedAt).TotalSeconds;
        var actions = current.ChargeActions.ToDictionary(item => item.Action);
        var pair = GetPair(execution.ActiveChargePair);
        var requiredUnlocked = execution.ExecutedAction switch
        {
            XaiverMachinistOverheatAction.HeatBlast when execution.EffectiveLevel >= 50 =>
                new[] { XaiverMachinistChargeAction.GaussRound, XaiverMachinistChargeAction.Ricochet },
            XaiverMachinistOverheatAction.HeatBlast =>
                new[] { XaiverMachinistChargeAction.GaussRound },
            XaiverMachinistOverheatAction.BlazingShot when execution.EffectiveLevel >= 92 =>
                new[] { XaiverMachinistChargeAction.DoubleCheck, XaiverMachinistChargeAction.Checkmate },
            XaiverMachinistOverheatAction.BlazingShot =>
                new[] { XaiverMachinistChargeAction.GaussRound, XaiverMachinistChargeAction.Ricochet },
            _ => Array.Empty<XaiverMachinistChargeAction>()
        };
        var requiredLocked = execution.ExecutedAction switch
        {
            XaiverMachinistOverheatAction.HeatBlast when execution.EffectiveLevel < 50 =>
                new[] { XaiverMachinistChargeAction.Ricochet, XaiverMachinistChargeAction.DoubleCheck, XaiverMachinistChargeAction.Checkmate },
            XaiverMachinistOverheatAction.HeatBlast =>
                new[] { XaiverMachinistChargeAction.DoubleCheck, XaiverMachinistChargeAction.Checkmate },
            XaiverMachinistOverheatAction.BlazingShot when execution.EffectiveLevel < 92 =>
                new[] { XaiverMachinistChargeAction.DoubleCheck, XaiverMachinistChargeAction.Checkmate },
            _ => new[] { XaiverMachinistChargeAction.GaussRound, XaiverMachinistChargeAction.Ricochet }
        };
        if (requiredUnlocked.Any(action => !actions[action].Unlocked) ||
            requiredLocked.Any(action => actions[action].Unlocked))
            return Reject(XaiverCooldownUpdateStatus.RejectedLevelMapping, current,
                "The supplied unlock state does not match the event's effective level.");

        var eligiblePair = pair.Intersect(requiredUnlocked).ToArray();

        var next = new List<XaiverMachinistChargeCooldown>(actions.Count);
        foreach (var item in actions.Values.OrderBy(item => item.Action))
        {
            var remaining = Math.Max(0, item.RemainingSeconds - elapsed);
            if (eligiblePair.Contains(item.Action) && item.Unlocked && item.CurrentCharges < item.MaximumCharges)
                remaining = Math.Max(0, remaining - OverheatChargeRecastReductionSeconds);

            next.Add(item with { RemainingSeconds = remaining });
        }

        var updated = new XaiverMachinistCooldownState(
            execution.OccurredAt, execution.Sequence, next);
        return new(XaiverCooldownUpdateStatus.Applied, updated,
            $"Applied the verified 15-second Overheat recast reduction to {execution.ActiveChargePair}; source: {execution.Source}.");
    }

    /// <summary>Replaces a projection with a newer authoritative host observation.</summary>
    public static XaiverCooldownUpdateResult Reconcile(
        XaiverMachinistCooldownState current,
        XaiverMachinistCooldownState authoritative)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(authoritative);

        if (!IsValidState(current) || !IsValidState(authoritative))
            return Reject(XaiverCooldownUpdateStatus.RejectedInvalidValue, current,
                "Current or authoritative cooldown snapshot is invalid.");

        if (authoritative.Sequence <= current.Sequence)
            return Reject(XaiverCooldownUpdateStatus.RejectedStaleSequence, current,
                "Authoritative cooldown sequence must be newer than the current projection.");

        if (authoritative.ObservedAt < current.ObservedAt)
            return Reject(XaiverCooldownUpdateStatus.RejectedStaleTimestamp, current,
                "Authoritative cooldown timestamp cannot precede the current observation.");

        return new(XaiverCooldownUpdateStatus.Reconciled, authoritative,
            "Projection replaced by a newer authoritative cooldown observation.");
    }

    /// <summary>
    /// Atomically applies ordered, confirmed execution events through a caller
    /// supplied horizon. Events beyond the horizon are ignored after validating
    /// global sequence/timestamp order. No casts or cooldowns are inferred.
    /// </summary>
    public static XaiverMachinistCooldownProjectionResult Project(
        XaiverMachinistCooldownState current,
        IReadOnlyList<XaiverMachinistOverheatExecutionEvent> events,
        DateTimeOffset through)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(events);

        if (!IsValidState(current))
            return new(false, current, 0, XaiverCooldownUpdateStatus.RejectedInvalidValue,
                "Starting cooldown snapshot is invalid.");

        if (through < current.ObservedAt)
            return new(false, current, 0, XaiverCooldownUpdateStatus.RejectedStaleTimestamp,
                "Projection horizon cannot precede the starting cooldown snapshot.");

        long previousSequence = current.Sequence;
        var previousTimestamp = current.ObservedAt;
        foreach (var item in events)
        {
            if (item is null)
                return new(false, current, 0, XaiverCooldownUpdateStatus.RejectedInvalidValue,
                    "Projection contains a null execution event.");
            if (item.Sequence <= previousSequence)
                return new(false, current, 0, XaiverCooldownUpdateStatus.RejectedStaleSequence,
                    "Execution events must be strictly increasing by sequence.");
            if (item.OccurredAt < previousTimestamp)
                return new(false, current, 0, XaiverCooldownUpdateStatus.RejectedStaleTimestamp,
                    "Execution events must be ordered by non-decreasing timestamp.");
            previousSequence = item.Sequence;
            previousTimestamp = item.OccurredAt;
        }

        var projected = current;
        var applied = 0;
        foreach (var item in events)
        {
            if (item.OccurredAt > through)
                continue;

            var result = ApplyExecution(projected, item);
            if (!result.Accepted)
                return new(false, current, 0, result.Status,
                    $"Cooldown projection rejected atomically: {result.Reason}");

            projected = result.State;
            applied++;
        }

        // Advance the remaining cooldown timers to the requested horizon.
        var elapsedToHorizon = (through - projected.ObservedAt).TotalSeconds;
        var advanced = projected.ChargeActions
            .Select(item => item with
            {
                RemainingSeconds = Math.Max(0, item.RemainingSeconds - elapsedToHorizon)
            })
            .ToArray();
        projected = projected with { ObservedAt = through, ChargeActions = advanced };

        return new(true, projected, applied, null,
            $"Projected {applied} confirmed Overheat execution event(s) through {through:O}.");
    }

    private static bool HasValidLevelMapping(XaiverMachinistOverheatExecutionEvent item)
    {
        if (item.EffectiveLevel is < 35 or > 100)
            return false;

        if (item.ExecutedAction == XaiverMachinistOverheatAction.HeatBlast)
            return item.EffectiveLevel < 68 &&
                   item.ActiveChargePair == XaiverMachinistChargeActionPair.GaussRoundRicochet;

        if (item.ExecutedAction == XaiverMachinistOverheatAction.BlazingShot)
            return item.EffectiveLevel >= 68 &&
                   (item.EffectiveLevel < 92
                       ? item.ActiveChargePair == XaiverMachinistChargeActionPair.None
                       : item.ActiveChargePair == XaiverMachinistChargeActionPair.DoubleCheckCheckmate);

        return false;
    }

    private static XaiverMachinistChargeAction[] GetPair(XaiverMachinistChargeActionPair pair) =>
        pair switch
        {
            XaiverMachinistChargeActionPair.None => Array.Empty<XaiverMachinistChargeAction>(),
            XaiverMachinistChargeActionPair.GaussRoundRicochet =>
                new[] { XaiverMachinistChargeAction.GaussRound, XaiverMachinistChargeAction.Ricochet },
            XaiverMachinistChargeActionPair.DoubleCheckCheckmate =>
                new[] { XaiverMachinistChargeAction.DoubleCheck, XaiverMachinistChargeAction.Checkmate },
            _ => Array.Empty<XaiverMachinistChargeAction>()
        };

    private static bool IsValidState(XaiverMachinistCooldownState state)
    {
        if (state.Sequence < 0 || state.ChargeActions is null ||
            state.ChargeActions.Count != 4 ||
            state.ChargeActions.Any(item => item is null) ||
            state.ChargeActions.Select(item => item.Action).Distinct().Count() != 4 ||
            state.ChargeActions.Any(item => !Enum.IsDefined(item.Action)) ||
            !Enum.GetValues<XaiverMachinistChargeAction>().All(action =>
                state.ChargeActions.Any(item => item.Action == action)))
            return false;

        return state.ChargeActions.All(item =>
            double.IsFinite(item.RemainingSeconds) &&
            item.RemainingSeconds >= 0 &&
            item.MaximumCharges is >= 0 and <= 3 &&
            item.CurrentCharges >= 0 &&
            item.CurrentCharges <= item.MaximumCharges &&
            (item.Unlocked
                ? item.MaximumCharges > 0
                : item.MaximumCharges == 0 && item.CurrentCharges == 0 && item.RemainingSeconds == 0) &&
            (item.CurrentCharges != item.MaximumCharges || item.RemainingSeconds == 0));
    }

    private static XaiverCooldownUpdateResult Reject(
        XaiverCooldownUpdateStatus status,
        XaiverMachinistCooldownState current,
        string reason) => new(status, current, reason);
}

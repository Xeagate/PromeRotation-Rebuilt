namespace PromeRotation.Rebuilt.Engine;

/// <summary>
/// Semantic MCH decision intents. These are not game action IDs and cannot be
/// submitted to the client; a separately verified action-data adapter must map them.
/// </summary>
public enum XaiverMachinistIntent
{
    None,
    ContinueOverheatSingleTarget,
    ContinueOverheatArea,
    UsePreparedTool,
    UseDrill,
    UseAirAnchor,
    UseChainsaw,
    UseExcavator,
    UseFullMetalField,
    ContinueCombo,
    UseWildfire,
    ActivateHypercharge,
    DeployAutomatonQueen,
    UseSingleTargetChargeAction,
    UseAreaChargeAction,
    UseBarrelStabilizer,
    UseAreaFiller
}

public sealed record XaiverMachinistState(
    bool InCombat,
    bool HasTarget,
    int TargetCount,
    bool GcdReady,
    double Heat,
    double Battery,
    bool OverheatActive,
    bool SingleTargetOverheatActionReady,
    bool AreaOverheatActionReady,
    bool WildfireReady,
    bool BurstWindowActive,
    bool HyperchargeReady,
    bool AutomatonQueenReady,
    bool ReassembleReady,
    bool DrillReady,
    bool AirAnchorReady,
    bool ChainsawReady,
    bool ExcavatorReady,
    bool FullMetalFieldReady,
    bool ComboAvailable,
    bool SingleTargetChargeActionReady,
    bool AreaChargeActionReady,
    bool BarrelStabilizerReady,
    bool SingleTargetChargeAtCap = false,
    bool AreaChargeAtCap = false,
    bool HyperchargedStatusActive = false,
    int AvailableOgcdSlots = 1)
{
    /// <summary>Readiness of the applicable Spread Shot or Scattergun. Null preserves legacy snapshot behavior.</summary>
    public bool? AreaFillerReady { get; init; }
}

public sealed record XaiverMachinistOptions(
    bool AutoAoE = true,
    int AoETargetThreshold = 3,
    bool BurstAlignment = true,
    bool Wildfire = true,
    bool Overheat = true,
    bool AutomatonQueen = true,
    bool Reassemble = true,
    bool SpendChargesFreely = false,
    double HyperchargeHeatThreshold = 50,
    double QueenBatteryThreshold = 50);

public sealed record XaiverMachinistPlan(
    XaiverMachinistIntent GcdIntent,
    XaiverMachinistIntent OgcdIntent,
    string GcdReason,
    string OgcdReason,
    bool UseAoEMode,
    XaiverMachinistIntent PreparedToolIntent = XaiverMachinistIntent.None,
    XaiverMachinistIntent AdditionalOgcdIntent = XaiverMachinistIntent.None,
    string AdditionalOgcdReason = "No second off-global-cooldown action selected.");

public sealed record XaiverMachinistBurstWindow(
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    DateTimeOffset? TargetValidUntil);

public sealed record XaiverMachinistProjectedPlanResult(
    bool Success,
    XaiverMachinistPlan? Plan,
    XaiverMachinistProjectionResult Projection,
    string Reason);

public sealed record XaiverMachinistCooldownPlanResult(
    bool Success,
    XaiverMachinistPlan? Plan,
    XaiverMachinistChargeReadiness ChargeReadiness,
    string Reason);

public sealed record XaiverMachinistIntegratedProjectionResult(
    bool Success,
    XaiverMachinistPlan? Plan,
    XaiverMachinistProjectionResult ResourceProjection,
    XaiverMachinistCooldownProjectionResult CooldownProjection,
    XaiverMachinistChargeReadiness ChargeReadiness,
    string Reason);



/// <summary>
/// Deterministic, host-neutral first-pass MCH policy. It consumes already
/// normalized semantic state and returns intents only; it has no game API,
/// action IDs, timers, memory access, or action-submission capability.
/// </summary>
public sealed class XaiverMachinistPlanner
{
    private const double HyperchargeHeatCost = 50;
    private const double QueenBatteryCost = 50;

    /// <summary>
    /// Evaluates the planner using charge availability from an authoritative,
    /// level-adjusted cooldown snapshot instead of caller-supplied charge flags.
    /// Invalid or ambiguous cooldown state suppresses the plan.
    /// </summary>
    public XaiverMachinistCooldownPlanResult EvaluateWithCooldowns(
        XaiverMachinistState state,
        XaiverMachinistCooldownState cooldowns,
        XaiverMachinistOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(cooldowns);

        var readiness = XaiverMachinistCooldownLedger.ReadChargeReadiness(cooldowns);
        if (!readiness.Success)
            return new(false, null, readiness,
                "Cooldown state is invalid or ambiguous; MCH planner evaluation was suppressed.");

        var normalized = state with
        {
            SingleTargetChargeActionReady = readiness.SingleTargetReady,
            AreaChargeActionReady = readiness.AreaReady,
            SingleTargetChargeAtCap = readiness.SingleTargetAtCap,
            AreaChargeAtCap = readiness.AreaAtCap
        };
        var plan = Evaluate(normalized, options);
        return new(true, plan, readiness,
            "MCH planner evaluated using level-adjusted charge availability from the cooldown snapshot.");
    }

    /// <summary>
    /// Evaluates the semantic planner against a caller-supplied burst window.
    /// No duration or target lifetime is guessed: Wildfire alignment is active
    /// only while the window is open and target validity covers its end.
    /// </summary>
    public XaiverMachinistPlan EvaluateAt(
        XaiverMachinistState state,
        DateTimeOffset now,
        XaiverMachinistBurstWindow? burstWindow,
        XaiverMachinistOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        var active = false;
        if (burstWindow is not null)
        {
            if (burstWindow.EndsAt <= burstWindow.StartsAt)
                throw new ArgumentException("Burst window end must be later than its start.", nameof(burstWindow));
            active = now >= burstWindow.StartsAt &&
                     now < burstWindow.EndsAt &&
                     burstWindow.TargetValidUntil is not null &&
                     burstWindow.TargetValidUntil.Value >= burstWindow.EndsAt;
        }

        return Evaluate(state with { BurstWindowActive = active }, options);
    }

    /// <summary>
    /// Projects explicitly supplied resource events to a horizon and evaluates
    /// the planner against that projected gauge state. Invalid projections fail
    /// closed and produce no plan.
    /// </summary>
    public XaiverMachinistProjectedPlanResult EvaluateProjected(
        XaiverMachinistState state,
        XaiverMachinistResourceState resources,
        IReadOnlyList<XaiverMachinistResourceEvent> events,
        DateTimeOffset through,
        XaiverMachinistOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(events);

        var projection = XaiverMachinistResourceLedger.Project(resources, events, through);
        if (!projection.Success)
            return new(false, null, projection,
                "Resource projection failed; planner evaluation was suppressed.");

        var plan = Evaluate(state, projection.State, options);
        return new(true, plan, projection,
            "Planner evaluated against the projected resource state.");
    }

    /// <summary>
    /// Projects explicit Heat/Battery events, then evaluates against the same
    /// caller-supplied burst window used by the time-aware planner. This keeps
    /// resource forecasting and Wildfire timing in one fail-closed decision.
    /// </summary>
    public XaiverMachinistProjectedPlanResult EvaluateProjectedAt(
        XaiverMachinistState state,
        XaiverMachinistResourceState resources,
        IReadOnlyList<XaiverMachinistResourceEvent> events,
        DateTimeOffset through,
        XaiverMachinistBurstWindow? burstWindow,
        XaiverMachinistOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(events);

        var projection = XaiverMachinistResourceLedger.Project(resources, events, through);
        if (!projection.Success)
            return new(false, null, projection,
                "Resource projection failed; time-aware planner evaluation was suppressed.");

        var projectedState = state with
        {
            Heat = projection.State.Heat,
            Battery = projection.State.Battery
        };
        // The burst window is evaluated at the same instant as the projected
        // resource state; mixing different timestamps would create a false plan.
        var plan = EvaluateAt(projectedState, through, burstWindow, options);
        return new(true, plan, projection,
            "Time-aware planner evaluated against the projected resource state.");
    }

    /// <summary>
    /// Evaluates the semantic rotation using the latest resource-ledger values.
    /// The ledger snapshot supplies Heat/Battery; all other combat state remains
    /// caller-supplied and must come from an independently approved snapshot.
    /// </summary>
    /// <summary>
    /// Projects Heat/Battery and charge cooldown events to one shared timestamp,
    /// derives charge readiness from the projected cooldown snapshot, and
    /// evaluates the time-aware planner. Any invalid projection suppresses the plan.
    /// </summary>
    public XaiverMachinistIntegratedProjectionResult EvaluateProjectedWithCooldownsAt(
        XaiverMachinistState state,
        XaiverMachinistResourceState resources,
        IReadOnlyList<XaiverMachinistResourceEvent> resourceEvents,
        XaiverMachinistCooldownState cooldowns,
        IReadOnlyList<XaiverMachinistOverheatExecutionEvent> cooldownEvents,
        DateTimeOffset through,
        XaiverMachinistBurstWindow? burstWindow,
        XaiverMachinistOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(resourceEvents);
        ArgumentNullException.ThrowIfNull(cooldowns);
        ArgumentNullException.ThrowIfNull(cooldownEvents);

        var resourceProjection = XaiverMachinistResourceLedger.Project(
            resources, resourceEvents, through);
        var cooldownProjection = XaiverMachinistCooldownLedger.Project(
            cooldowns, cooldownEvents, through);
        var readiness = XaiverMachinistCooldownLedger.ReadChargeReadiness(cooldownProjection.State);

        if (!resourceProjection.Success || !cooldownProjection.Success || !readiness.Success)
            return new(false, null, resourceProjection, cooldownProjection, readiness,
                "Resource, cooldown, or charge-readiness validation failed; integrated MCH planning was suppressed.");

        var normalized = state with
        {
            Heat = resourceProjection.State.Heat,
            Battery = resourceProjection.State.Battery,
            SingleTargetChargeActionReady = readiness.SingleTargetReady,
            AreaChargeActionReady = readiness.AreaReady,
            SingleTargetChargeAtCap = readiness.SingleTargetAtCap,
            AreaChargeAtCap = readiness.AreaAtCap
        };
        var plan = EvaluateAt(normalized, through, burstWindow, options);
        return new(true, plan, resourceProjection, cooldownProjection, readiness,
            "MCH planner evaluated at one timestamp using projected resources, confirmed cooldown events, and the supplied burst window.");
    }

    public XaiverMachinistPlan Evaluate(
        XaiverMachinistState state,
        XaiverMachinistResourceState resources,
        XaiverMachinistOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(resources);
        if (resources.Sequence < 0)
            throw new ArgumentOutOfRangeException(nameof(resources),
                "Resource snapshot sequence cannot be negative.");

        return Evaluate(state with
        {
            Heat = resources.Heat,
            Battery = resources.Battery
        }, options);
    }

    public XaiverMachinistPlan Evaluate(
        XaiverMachinistState state,
        XaiverMachinistOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        options ??= new XaiverMachinistOptions();
        Validate(state, options);

        var aoe = options.AutoAoE && state.TargetCount >= options.AoETargetThreshold;
        if (!state.InCombat || !state.HasTarget)
            return new(XaiverMachinistIntent.None, XaiverMachinistIntent.None,
                "Combat target is unavailable.", "Combat target is unavailable.", aoe);

        var gcd = XaiverMachinistIntent.None;
        var preparedToolIntent = XaiverMachinistIntent.None;
        var gcdReason = "No verified semantic GCD candidate is ready.";
        if (state.GcdReady)
        {
            if (options.Overheat && state.OverheatActive &&
                ((aoe && state.AreaOverheatActionReady) || state.SingleTargetOverheatActionReady))
            {
                var useAreaOverheat = aoe && state.AreaOverheatActionReady;
                gcd = useAreaOverheat ? XaiverMachinistIntent.ContinueOverheatArea : XaiverMachinistIntent.ContinueOverheatSingleTarget;
                gcdReason = useAreaOverheat
                    ? "Continue the active Overheat sequence with its AoE action."
                    : "Continue the active Overheat sequence with its single-target action.";
            }
            else if (options.Reassemble && state.ReassembleReady)
            {
                var prepared = SelectBestReassembleTool(state);
                if (prepared != XaiverMachinistIntent.None)
                {
                    gcd = XaiverMachinistIntent.UsePreparedTool;
                    preparedToolIntent = prepared;
                    gcdReason = $"Spend Reassemble on {prepared}.";
                }
            }

            if (gcd == XaiverMachinistIntent.None)
            {
                gcd = SelectBestTool(state, aoe);
                if (gcd != XaiverMachinistIntent.None)
                    gcdReason = "Use the highest-priority ready tool for the selected target mode.";
                else if (aoe && state.AreaFillerReady == true)
                {
                    gcd = XaiverMachinistIntent.UseAreaFiller;
                    gcdReason = "Use the ready level-adjusted AoE filler.";
                }
                else if (state.ComboAvailable)
                {
                    gcd = XaiverMachinistIntent.ContinueCombo;
                    gcdReason = aoe && state.AreaFillerReady is null
                        ? "Use the legacy filler readiness signal in AoE mode."
                        : "Continue the single-target combo.";
                }
            }
        }
        else
        {
            gcdReason = "Global cooldown is not ready.";
        }

        var ogcdCandidates = new List<(XaiverMachinistIntent Intent, string Reason)>();
        if (state.AvailableOgcdSlots > 0)
        {
            if (options.Wildfire && state.WildfireReady &&
                (!options.BurstAlignment || state.BurstWindowActive))
                ogcdCandidates.Add((XaiverMachinistIntent.UseWildfire,
                    "Wildfire is enabled and the target is valid."));
            if (state.BarrelStabilizerReady && !state.HyperchargedStatusActive)
                ogcdCandidates.Add((XaiverMachinistIntent.UseBarrelStabilizer,
                    "Barrel Stabilizer is ready and its Hypercharged status is not already active."));
            if (options.Overheat && !state.OverheatActive && state.HyperchargeReady &&
                state.Heat >= Math.Max(HyperchargeHeatCost, options.HyperchargeHeatThreshold))
                ogcdCandidates.Add((XaiverMachinistIntent.ActivateHypercharge,
                    "Heat meets the configured Hypercharge threshold."));
            if (options.AutomatonQueen && state.AutomatonQueenReady &&
                state.Battery >= Math.Max(QueenBatteryCost, options.QueenBatteryThreshold))
                ogcdCandidates.Add((XaiverMachinistIntent.DeployAutomatonQueen,
                    "Battery meets the configured Queen deployment threshold."));
            if (state.SingleTargetChargeActionReady &&
                (options.SpendChargesFreely || state.SingleTargetChargeAtCap))
                ogcdCandidates.Add((XaiverMachinistIntent.UseSingleTargetChargeAction,
                    "Use a ready single-target charge action under the configured charge policy."));
            if (state.AreaChargeActionReady &&
                (options.SpendChargesFreely || state.AreaChargeAtCap))
                ogcdCandidates.Add((XaiverMachinistIntent.UseAreaChargeAction,
                    "Use a ready area charge action under the configured charge policy."));
        }

        var ogcd = ogcdCandidates.Count > 0
            ? ogcdCandidates[0].Intent
            : XaiverMachinistIntent.None;
        var ogcdReason = state.AvailableOgcdSlots == 0
            ? "No legal off-global-cooldown weave slot is available."
            : ogcdCandidates.Count > 0
                ? ogcdCandidates[0].Reason
                : "No eligible off-global-cooldown action is ready.";
        var additionalOgcd = state.AvailableOgcdSlots > 1 && ogcdCandidates.Count > 1
            ? ogcdCandidates[1].Intent
            : XaiverMachinistIntent.None;
        var additionalOgcdReason = additionalOgcd != XaiverMachinistIntent.None
            ? ogcdCandidates[1].Reason
            : state.AvailableOgcdSlots == 0
                ? "No legal weave slot is available for a second off-global-cooldown action."
                : state.AvailableOgcdSlots == 1 && ogcdCandidates.Count > 1
                    ? "Only one legal weave slot is available; lower-priority oGCD candidates were deferred."
                    : "No second eligible off-global-cooldown action is ready.";

        return new(gcd, ogcd, gcdReason, ogcdReason, aoe, preparedToolIntent,
            additionalOgcd, additionalOgcdReason);
    }

    private static XaiverMachinistIntent SelectBestTool(XaiverMachinistState state, bool aoe)
    {
        // Semantic preference only. Patch-specific potency, unlock and action
        // replacement validation must be supplied by the verified action catalog.
        if (state.FullMetalFieldReady) return XaiverMachinistIntent.UseFullMetalField;
        if (aoe)
        {
            if (state.ExcavatorReady) return XaiverMachinistIntent.UseExcavator;
            if (state.ChainsawReady) return XaiverMachinistIntent.UseChainsaw;
            if (state.DrillReady) return XaiverMachinistIntent.UseDrill;
            if (state.AirAnchorReady) return XaiverMachinistIntent.UseAirAnchor;
        }
        else
        {
            if (state.DrillReady) return XaiverMachinistIntent.UseDrill;
            if (state.AirAnchorReady) return XaiverMachinistIntent.UseAirAnchor;
            if (state.ChainsawReady) return XaiverMachinistIntent.UseChainsaw;
            if (state.ExcavatorReady) return XaiverMachinistIntent.UseExcavator;
        }
        return XaiverMachinistIntent.None;
    }

    private static XaiverMachinistIntent SelectBestReassembleTool(XaiverMachinistState state)
    {
        // Full Metal Field is explicitly unaffected by Reassemble in the official job guide.
        if (state.DrillReady) return XaiverMachinistIntent.UseDrill;
        if (state.AirAnchorReady) return XaiverMachinistIntent.UseAirAnchor;
        if (state.ChainsawReady) return XaiverMachinistIntent.UseChainsaw;
        if (state.ExcavatorReady) return XaiverMachinistIntent.UseExcavator;
        return XaiverMachinistIntent.None;
    }

    private static void Validate(XaiverMachinistState state, XaiverMachinistOptions options)
    {
        if (state.TargetCount < 0)
            throw new ArgumentOutOfRangeException(nameof(state), "Target count cannot be negative.");
        ValidateGauge(state.Heat, nameof(state.Heat));
        ValidateGauge(state.Battery, nameof(state.Battery));
        if (state.AvailableOgcdSlots is < 0 or > 2)
            throw new ArgumentOutOfRangeException(nameof(state), "Available oGCD weave slots must be between zero and two.");
        if (options.AoETargetThreshold < 1)
            throw new ArgumentOutOfRangeException(nameof(options), "AoE target threshold must be at least one.");
        ValidateGauge(options.HyperchargeHeatThreshold, nameof(options.HyperchargeHeatThreshold));
        ValidateGauge(options.QueenBatteryThreshold, nameof(options.QueenBatteryThreshold));
    }

    private static void ValidateGauge(double value, string name)
    {
        if (!double.IsFinite(value) || value is < 0 or > 100)
            throw new ArgumentOutOfRangeException(name, "MCH gauge values must be finite and between 0 and 100.");
    }
}

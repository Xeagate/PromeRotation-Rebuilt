namespace PromeRotation.Rebuilt.Engine;

/// <summary>
/// Semantic MCH decision intents. These are not game action IDs and cannot be
/// submitted to the client; a separately verified action-data adapter must map them.
/// </summary>
public enum XaiverMachinistIntent
{
    None,
    ContinueOverheat,
    UseAutoCrossbow,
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
    UseGaussRound,
    UseRicochet,
    UseBarrelStabilizer
}

public sealed record XaiverMachinistState(
    bool InCombat,
    bool HasTarget,
    int TargetCount,
    bool GcdReady,
    double Heat,
    double Battery,
    bool OverheatActive,
    bool HeatBlastReady,
    bool AutoCrossbowReady,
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
    bool GaussRoundReady,
    bool RicochetReady,
    bool BarrelStabilizerReady);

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
    double QueenBatteryThreshold = 50,
    double HeatOvercapGuard = 90,
    double BatteryOvercapGuard = 90);

public sealed record XaiverMachinistPlan(
    XaiverMachinistIntent GcdIntent,
    XaiverMachinistIntent OgcdIntent,
    string GcdReason,
    string OgcdReason,
    bool UseAoEMode,
    XaiverMachinistIntent PreparedToolIntent = XaiverMachinistIntent.None);

/// <summary>
/// Deterministic, host-neutral first-pass MCH policy. It consumes already
/// normalized semantic state and returns intents only; it has no game API,
/// action IDs, timers, memory access, or action-submission capability.
/// </summary>
public sealed class XaiverMachinistPlanner
{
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
                ((aoe && state.AutoCrossbowReady) || (!aoe && state.HeatBlastReady)))
            {
                gcd = aoe ? XaiverMachinistIntent.UseAutoCrossbow : XaiverMachinistIntent.ContinueOverheat;
                gcdReason = aoe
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
                else if (state.ComboAvailable)
                {
                    gcd = XaiverMachinistIntent.ContinueCombo;
                    gcdReason = aoe ? "Continue the AoE combo." : "Continue the single-target combo.";
                }
            }
        }
        else
        {
            gcdReason = "Global cooldown is not ready.";
        }

        var ogcd = XaiverMachinistIntent.None;
        var ogcdReason = "No eligible off-global-cooldown action is ready.";
        if (options.Wildfire && state.WildfireReady && (!options.BurstAlignment || state.BurstWindowActive))
        {
            ogcd = XaiverMachinistIntent.UseWildfire;
            ogcdReason = "Wildfire is enabled and the target is valid.";
        }
        else if (options.Overheat && state.HyperchargeReady &&
                 state.Heat >= options.HyperchargeHeatThreshold)
        {
            ogcd = XaiverMachinistIntent.ActivateHypercharge;
            ogcdReason = "Heat meets the configured Overheat threshold without approaching the overcap guard.";
        }
        else if (options.AutomatonQueen && state.AutomatonQueenReady &&
                 state.Battery >= options.QueenBatteryThreshold)
        {
            ogcd = XaiverMachinistIntent.DeployAutomatonQueen;
            ogcdReason = "Battery meets the configured Queen deployment threshold.";
        }
        else if (state.BarrelStabilizerReady && state.Heat <= options.HeatOvercapGuard - 10)
        {
            ogcd = XaiverMachinistIntent.UseBarrelStabilizer;
            ogcdReason = "Generate heat while preserving the configured overcap margin.";
        }
        else if (state.GaussRoundReady)
        {
            ogcd = XaiverMachinistIntent.UseGaussRound;
            ogcdReason = "Use a ready charge while no higher-priority burst action is selected.";
        }
        else if (state.RicochetReady)
        {
            ogcd = XaiverMachinistIntent.UseRicochet;
            ogcdReason = "Use a ready charge while no higher-priority burst action is selected.";
        }

        // Charge spending is deliberately conservative by default. This semantic
        // planner cannot know the true charge cap until the adapter supplies it.
        if (!options.SpendChargesFreely &&
            ogcd is XaiverMachinistIntent.UseGaussRound or XaiverMachinistIntent.UseRicochet)
        {
            ogcdReason += " Charge-reserve policy remains conservative pending verified charge-cap data.";
        }

        return new(gcd, ogcd, gcdReason, ogcdReason, aoe, preparedToolIntent);
    }

    private static XaiverMachinistIntent SelectBestTool(XaiverMachinistState state, bool aoe)
    {
        // Semantic preference only. Patch-specific potency, unlock and action
        // replacement validation must be supplied by the verified action catalog.
        if (state.DrillReady) return XaiverMachinistIntent.UseDrill;
        if (state.AirAnchorReady) return XaiverMachinistIntent.UseAirAnchor;
        if (state.ExcavatorReady) return XaiverMachinistIntent.UseExcavator;
        if (state.ChainsawReady) return XaiverMachinistIntent.UseChainsaw;
        if (state.FullMetalFieldReady) return XaiverMachinistIntent.UseFullMetalField;
        if (!aoe && state.ExcavatorReady) return XaiverMachinistIntent.UseExcavator;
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
        if (options.AoETargetThreshold < 1)
            throw new ArgumentOutOfRangeException(nameof(options), "AoE target threshold must be at least one.");
        ValidateGauge(options.HyperchargeHeatThreshold, nameof(options.HyperchargeHeatThreshold));
        ValidateGauge(options.QueenBatteryThreshold, nameof(options.QueenBatteryThreshold));
        ValidateGauge(options.HeatOvercapGuard, nameof(options.HeatOvercapGuard));
        ValidateGauge(options.BatteryOvercapGuard, nameof(options.BatteryOvercapGuard));
        if (options.HeatOvercapGuard < options.HyperchargeHeatThreshold ||
            options.BatteryOvercapGuard < options.QueenBatteryThreshold)
            throw new ArgumentException("Overcap guards must not be below their corresponding spend thresholds.", nameof(options));
    }

    private static void ValidateGauge(double value, string name)
    {
        if (!double.IsFinite(value) || value is < 0 or > 100)
            throw new ArgumentOutOfRangeException(name, "MCH gauge values must be finite and between 0 and 100.");
    }
}

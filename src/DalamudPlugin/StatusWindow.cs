using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Types;
using System.Numerics;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Glasswork.Dalamud;
using PromeRotation.Rebuilt.Engine;

namespace Xaiver.Dalamud;

internal sealed class StatusWindow : Window
{
    private readonly Configuration configuration;
    private readonly MachinistAutoRotation autoRotation;
    private readonly GlassworkHost glasswork;
    private readonly RangedLivePreview rangedPreview = new();
    private bool rangedPreviewArea;
    private uint labJob = 21;
    private bool roleCombat = true, roleTarget = true, roleArea, roleBurst = true;
    private bool roleGcd = true, roleWeave = true, roleReady = true, roleNeedsHealing = true;
    private int roleResource = -1;

    internal System.Action? OpenControl { get; set; }
    private readonly IXaiverSemanticRotation rotation = new XaiverMachinistSemanticRotation();
    private int diagnosticFeathers = 2;
    private bool diagnosticDancing;
    private int diagnosticResource = 50;
    private int diagnosticHealth = 75;
    private int diagnosticMp = 3000;
    private int targets = 1;
    private int heat = 50;
    private int battery = 50;
    private int slots = 1;
    private bool overheat;
    private bool burst = true;
    private bool drill = true;
    private bool wildfire = true;
    private bool reassemble = true;
    private XaiverSemanticRotationEvaluation? preview;
    private readonly XaiverAcrRegistry acrRegistry = new();

    public StatusWindow(Configuration configuration, MachinistAutoRotation autoRotation, GlassworkHost glasswork) : base("XaiverRotation###XaiverRotation — Read-only Preview")
    {
        this.configuration = configuration;
        this.autoRotation = autoRotation;
        this.glasswork = glasswork;
        Flags |= ImGuiWindowFlags.NoBackground;
        Size = new Vector2(560, 460);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public override void Draw()
    {
        var rounding = ImGui.GetStyle().WindowRounding;
        glasswork.DrawWindowBackground(rounding / glasswork.Scale, 0.75f, glasswork.Look.IsLight);
        if (ImGui.Button("Compact Control"))
            OpenControl?.Invoke();
        if (!ImGui.BeginTabBar("XaiverWorkspace"))
            return;

        if (ImGui.BeginTabItem("Combat"))
        {
            DrawCombat();
            ImGui.EndTabItem();
        }
        if (ImGui.BeginTabItem("Rotation Lab"))
        {
            DrawRotationLab();
            ImGui.EndTabItem();
        }
        if (ImGui.BeginTabItem("Job Lab"))
        {
            DrawJobLab();
            ImGui.EndTabItem();
        }
        if (ImGui.BeginTabItem("Diagnostics"))
        {
            DrawDiagnostics();
            ImGui.EndTabItem();
        }
        ImGui.EndTabBar();
    }

    private void DrawCombat()
    {
        if (Plugin.ClientState.IsPvP)
        {
            ImGui.TextUnformatted("Live features are disabled in PvP.");
            return;
        }
        var liveJob = XaiverRoleLab.Find(Plugin.ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0);
        if (liveJob.Capability is XaiverJobCapability.Offline)
        {
            ImGui.TextUnformatted($"{liveJob.Code} · Offline preview only");
            ImGui.TextWrapped("No live recommendations or action submission for this job. Open Job Lab to try a sample scenario.");
            return;
        }
        if (liveJob.Capability is XaiverJobCapability.Unsupported)
        {
            ImGui.TextUnformatted("No supported live job selected.");
            ImGui.TextWrapped("You can still open Job Lab and the offline Rotation Lab.");
            return;
        }
        if (!Plugin.ClientState.IsPvP && Plugin.ClientState.IsLoggedIn &&
            Plugin.ObjectTable.LocalPlayer?.ClassJob.RowId is 23 or 38)
        {
            ImGui.TextUnformatted("Bard / Dancer · read-only guidance");
            ImGui.Checkbox("Group suggestions (AoE)", ref rangedPreviewArea);
            rangedPreview.Refresh(rangedPreviewArea);
            ImGui.TextWrapped(rangedPreview.Gauge);
            ImGui.BulletText($"GCD: {rangedPreview.Gcd}");
            ImGui.BulletText($"oGCD: {rangedPreview.OffGcd}");
            ImGui.TextWrapped("Suggestions only. No actions are submitted for these jobs.");
            return;
        }

        ImGui.TextUnformatted("Machinist automatic rotation");
        if (!autoRotation.IsRunning)
        {
            var areaMode = configuration.MachinistAreaMode;
            if (ImGui.Checkbox("Group mode (AoE; select a target in a pack)", ref areaMode))
            {
                configuration.MachinistAreaMode = areaMode;
                configuration.Save();
            }
        }
        else
        {
            ImGui.TextUnformatted(autoRotation.AreaMode ? "Mode: group (AoE)" : "Mode: single target");
        }
        if (autoRotation.IsRunning)
        {
            if (ImGui.Button("Stop automatic rotation"))
                autoRotation.Stop();
        }
        else if (ImGui.Button("Start on current target"))
        {
            autoRotation.Start(configuration.MachinistAreaMode);
        }
        ImGui.TextWrapped(autoRotation.Status);
        ImGui.TextWrapped("Hotbar macros: /xaiver start, /xaiver stop, /xaiver toggle.");
        ImGui.TextWrapped("Closing both the workspace and Compact Control stops automatic rotation.");
        ImGui.Separator();
        var client = Plugin.ClientState;
        ImGui.TextUnformatted($"Client login: {(client.IsLoggedIn ? "Connected" : "Not logged in")}");
        if (client.IsLoggedIn)
        {
            ImGui.BulletText($"Territory: {client.TerritoryType}");
            ImGui.BulletText($"PvP: {client.IsPvP}");
            var player = Plugin.ObjectTable.LocalPlayer;
            if (player is not null)
            {
                ImGui.BulletText($"ClassJob row: {player.ClassJob.RowId}");
                ImGui.BulletText($"Level: {player.Level}");
                ImGui.BulletText($"In combat: {Plugin.Condition[ConditionFlag.InCombat]}");
                ImGui.BulletText($"Target selected: {Plugin.TargetManager.Target is not null}");
                if (!client.IsPvP && player.ClassJob.RowId == 31)
                {
                    var gauge = Plugin.JobGauges.Get<MCHGauge>();
                    var liveHeat = gauge.Heat;
                    var liveBattery = gauge.Battery;
                    var overheatMs = gauge.OverheatTimeRemaining;
                    var summonMs = gauge.SummonTimeRemaining;
                    if (liveHeat > 100 || liveBattery > 100)
                    {
                        ImGui.TextUnformatted("MCH gauge observation outside expected range.");
                    }
                    else
                    {
                        ImGui.ProgressBar(liveHeat / 100f, new Vector2(-1, 0), $"Heat {liveHeat} / 100");
                        ImGui.ProgressBar(liveBattery / 100f, new Vector2(-1, 0), $"Battery {liveBattery} / 100");
                        ImGui.BulletText($"Overheated: {gauge.IsOverheated}");
                        ImGui.BulletText($"Overheat remaining: {System.Math.Max(0, (int)overheatMs) / 1000.0:F1}s");
                        ImGui.BulletText($"Robot active: {gauge.IsRobotActive}");
                        ImGui.BulletText($"Summon remaining: {System.Math.Max(0, (int)summonMs) / 1000.0:F1}s");
                        ImGui.TextUnformatted("Live MCH resource guidance");
                        if (liveHeat == 100)
                            ImGui.TextWrapped("Heat is capped; further generation may be lost.");
                        if (liveBattery == 100)
                            ImGui.TextWrapped("Battery is capped; further generation may be lost.");
                        if (Plugin.Condition[ConditionFlag.InCombat] &&
                            Plugin.TargetManager.Target is IBattleNpc { IsTargetable: true, CurrentHp: > 0 })
                        {
                            var heatAdvice = XaiverMachinistGaugeAdvice.ForHeat(player.Level, liveHeat, gauge.IsOverheated);
                            var batteryAdvice = XaiverMachinistGaugeAdvice.ForBattery(player.Level, liveBattery, gauge.IsRobotActive);
                            if (heatAdvice is not null) ImGui.TextWrapped(heatAdvice);
                            if (batteryAdvice is not null) ImGui.TextWrapped(batteryAdvice);
                            if (heatAdvice is null && batteryAdvice is null)
                                ImGui.TextUnformatted("No resource-based suggestion at the moment.");
                            ImGui.TextWrapped("Gauge-based hints. Check your target, range, and hotbar for actual skill readiness.");
                        }
                        else
                        {
                            ImGui.TextWrapped("Enter PvE combat and select a living, targetable battle NPC to see gauge-based hints.");
                        }
                        if (ImGui.Button("Copy live resources to synthetic preview"))
                        {
                            heat = liveHeat;
                            battery = liveBattery;
                            overheat = gauge.IsOverheated;
                            preview = null;
                        }
                        ImGui.TextWrapped("Copying resources does not copy skill readiness or execute actions.");
                    }
                }
            }
            else
            {
                ImGui.TextUnformatted("Local player unavailable.");
            }
        }

    }

    private void DrawJobLab()
    {
        if (ImGui.BeginCombo("Job", XaiverRoleLab.Find(labJob).Code))
        {
            foreach (var entry in XaiverRoleLab.Jobs)
            {
                var mode = entry.Capability switch
                {
                    XaiverJobCapability.ManualStart => "manual start",
                    XaiverJobCapability.ReadOnly => "read-only live",
                    _ => "offline only",
                };
                if (ImGui.Selectable($"{entry.Code} · {entry.Role} · {mode}", entry.Row == labJob) && entry.Row != labJob)
                {
                    labJob = entry.Row;
                    roleResource = -1;
                }
            }
            ImGui.EndCombo();
        }

        var job = XaiverRoleLab.Find(labJob);
        if (job.Capability != XaiverJobCapability.Offline)
        {
            ImGui.TextWrapped(job.Code == "MCH"
                ? "Machinist has its own offline Rotation Lab. Open Combat for live controls."
                : "Open Combat on the selected job for live read-only guidance.");
            return;
        }

        ImGui.TextWrapped("Offline fixtures only. All gauges, readiness and party HP below are simulated. Nothing is sent to the game.");
        ImGui.Checkbox("In combat", ref roleCombat);
        ImGui.SameLine();
        ImGui.Checkbox("Enemy target", ref roleTarget);
        ImGui.SameLine();
        ImGui.Checkbox("AoE", ref roleArea);
        ImGui.Checkbox("Burst window", ref roleBurst);
        ImGui.SameLine();
        ImGui.Checkbox("GCD ready", ref roleGcd);
        ImGui.SameLine();
        ImGui.Checkbox("Weave available", ref roleWeave);
        ImGui.Checkbox("Supply sample action readiness", ref roleReady);
        if (job.Role == "Healer")
            ImGui.Checkbox("One party member needs healing", ref roleNeedsHealing);
        ImGui.InputInt("Resource (-1 = preset)", ref roleResource);
        try
        {
            var plan = XaiverRoleLab.EvaluateJob(labJob,
                new(roleCombat, roleTarget, roleArea, roleBurst, roleGcd, roleWeave, roleReady,
                    roleNeedsHealing, roleResource));
            ImGui.TextWrapped(plan.Scenario);
            ImGui.BulletText($"GCD: {plan.Gcd}");
            ImGui.BulletText($"oGCD: {plan.OffGcd}");
        }
        catch (System.ArgumentOutOfRangeException ex)
        {
            ImGui.TextWrapped(ex.Message);
        }
    }

    private void DrawDiagnostics()
    {
        ImGui.BulletText($"Engine contract: {typeof(CombatSnapshot).FullName}");
        ImGui.BulletText($"Default rotation provider: {configuration.DefaultRotationProvider}");

        if (configuration.ShowAdvancedDiagnostics)
        {
            ImGui.BulletText("Live client status connected; combat snapshot not connected");
            ImGui.BulletText($"XaiverRotation job catalog: {acrRegistry.Jobs.Count} jobs");
            ImGui.BulletText($"Registered resolvers: {acrRegistry.RegisteredRotationCount}");
            ImGui.BulletText($"Prototype profiles: {acrRegistry.Jobs.Count(job => job.Status == XaiverImplementationStatus.Prototype)}");
            ImGui.BulletText($"Production-ready profiles: {acrRegistry.Jobs.Count(job => job.Status == XaiverImplementationStatus.Available)} / {acrRegistry.Jobs.Count}");
            ImGui.BulletText("Offline diagnostic coverage: 21 jobs; MCH semantic prototype only");
            ImGui.BulletText("ACR host registration: not enabled");
            ImGui.BulletText($"MCH action submission: {(autoRotation.IsRunning ? "Active" : "Off")}");
            ImGui.BulletText("Movement commands: disabled");
        }
        else
        {
            ImGui.TextWrapped("Advanced diagnostics are hidden. Open XaiverRotation Settings to show them.");
        }

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextUnformatted("Role diagnostics (synthetic examples)");
        ImGui.SliderInt("Example resource (%)", ref diagnosticResource, 0, 100);
        ImGui.SliderInt("Example health (%)", ref diagnosticHealth, 0, 100);
        ImGui.SliderInt("Example MP", ref diagnosticMp, 0, 10000);
        var tank = XaiverTankDiagnostics.Inspect("DRK", diagnosticResource, 100, diagnosticHealth, 0, diagnosticMp, 3000);
        foreach (var note in tank) ImGui.TextWrapped($"Tank: {note}");
        var healer = XaiverHealerDiagnostics.Inspect("WHM", new double[] { diagnosticHealth }, 60, diagnosticResource, 100, diagnosticMp, 3000);
        ImGui.TextWrapped($"Healer: low health={healer.MembersBelowThreshold}, fallen={healer.FallenMembers}, capped={healer.ResourceCapped}");
        var melee = XaiverMeleeDiagnostics.Inspect("SAM", diagnosticResource, 100, 10, 10, 3, 3);
        ImGui.TextWrapped($"Melee: capped={melee.ResourceCapped}");
        var caster = XaiverCasterDiagnostics.Inspect("BLM", diagnosticResource, 100, diagnosticMp, 3000, false, 0, 10);
        ImGui.TextWrapped($"Caster: capped={caster.ResourceCapped}, MP below reserve={caster.MpBelowReserve}");
        foreach (var note in XaiverRangedDiagnostics.InspectBard(diagnosticResource, 20, 30))
            ImGui.TextWrapped($"BRD: {note}");
        ImGui.SliderInt("Example DNC feathers", ref diagnosticFeathers, 0, 4);
        ImGui.Checkbox("Example dance active", ref diagnosticDancing);
        var dancer = XaiverRangedDiagnostics.InspectDancer(diagnosticResource, diagnosticFeathers, diagnosticDancing);
        ImGui.TextWrapped($"DNC: {dancer.Count} observations");
        foreach (var note in dancer)
            ImGui.TextWrapped($"DNC: {note}");
        ImGui.TextWrapped("Normalized examples only; not actual job gauge capacities.");
    }

    private void DrawRotationLab()
    {
        ImGui.TextUnformatted("Machinist simulation");
        ImGui.TextWrapped("Synthetic inputs only. Unlisted readiness flags are false except combo, Hypercharge and Queen. No game actions are sent.");
        ImGui.SliderInt("Targets", ref targets, 1, 20);
        ImGui.SliderInt("Heat", ref heat, 0, 100);
        ImGui.SliderInt("Battery", ref battery, 0, 100);
        ImGui.SliderInt("Weave slots", ref slots, 0, 2);
        ImGui.Checkbox("Overheat active", ref overheat);
        ImGui.Checkbox("Burst window", ref burst);
        ImGui.Checkbox("Drill ready", ref drill);
        ImGui.Checkbox("Wildfire ready", ref wildfire);
        ImGui.Checkbox("Reassemble ready", ref reassemble);
        if (ImGui.Button("Evaluate synthetic state"))
        {
            preview = rotation.Evaluate(new XaiverMachinistState(
                InCombat: true, HasTarget: true, TargetCount: targets,
                GcdReady: true, Heat: heat, Battery: battery,
                OverheatActive: overheat, SingleTargetOverheatActionReady: overheat,
                AreaOverheatActionReady: overheat, WildfireReady: wildfire,
                BurstWindowActive: burst, HyperchargeReady: !overheat,
                AutomatonQueenReady: true, ReassembleReady: reassemble,
                DrillReady: drill, AirAnchorReady: false, ChainsawReady: false,
                ExcavatorReady: false, FullMetalFieldReady: false, ComboAvailable: true,
                SingleTargetChargeActionReady: false, AreaChargeActionReady: false,
                BarrelStabilizerReady: false, AvailableOgcdSlots: slots));
        }
        if (preview is not null)
        {
            ImGui.TextWrapped($"Last evaluation: {(preview.UseAoE ? "AoE" : "Single target")}");
            ImGui.TextWrapped($"Rotation: {preview.Rotation} ({preview.Job})");
            ImGui.TextWrapped($"Prepared tool: {preview.PreparedTool}");
            foreach (var decision in preview.Decisions)
                ImGui.TextWrapped($"{decision.Lane}: {decision.Intent} — {decision.Reason}");
        }

        ImGui.Spacing();
    }
}

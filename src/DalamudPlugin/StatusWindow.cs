using System.Numerics;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using PromeRotation.Rebuilt.Engine;

namespace Xaiver.Dalamud;

internal sealed class StatusWindow : Window
{
    private readonly Configuration configuration;
    private readonly IXaiverSemanticRotation rotation = new XaiverMachinistSemanticRotation();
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

    public StatusWindow(Configuration configuration) : base("XaiverRotation — Read-only Preview")
    {
        this.configuration = configuration;
        Size = new Vector2(620, 680);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public override void Draw()
    {
        ImGui.TextUnformatted("XaiverRotation");
        ImGui.Separator();

        ImGui.TextWrapped("The Dalamud API 15 plugin shell is loaded. The offline resolver engine is linked into this plugin build.");
        ImGui.BulletText($"Engine contract: {typeof(CombatSnapshot).FullName}");
        ImGui.BulletText($"Default rotation provider: {configuration.DefaultRotationProvider}");
        ImGui.BulletText("Provider mode: built-in XaiverRotation provider selected; read-only preview only");

        if (configuration.ShowAdvancedDiagnostics)
        {
            ImGui.BulletText("Host combat snapshot: not connected");
            ImGui.BulletText($"XaiverRotation job catalog: {acrRegistry.Jobs.Count} jobs");
            ImGui.BulletText($"Registered resolvers: {acrRegistry.RegisteredRotationCount}");
            ImGui.BulletText($"Prototype profiles: {acrRegistry.Jobs.Count(job => job.Status == XaiverImplementationStatus.Prototype)}");
            ImGui.BulletText($"Production-ready profiles: {acrRegistry.Jobs.Count(job => job.Status == XaiverImplementationStatus.Available)} / {acrRegistry.Jobs.Count}");
            ImGui.BulletText("Job rotation coverage: not implemented yet");
            ImGui.BulletText("ACR host registration: not enabled");
            ImGui.BulletText("Action submission: disabled");
            ImGui.BulletText("Movement commands: disabled");
        }
        else
        {
            ImGui.TextWrapped("Advanced diagnostics are hidden. Open XaiverRotation Settings to show them.");
        }

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextUnformatted("MCH offline decision preview");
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
        ImGui.TextWrapped("This build is intentionally read-only. It does not read game memory, intercept packets, submit actions, or automate combat. A live adapter remains blocked pending a verified public host contract and an approved compatibility test environment.");
    }
}

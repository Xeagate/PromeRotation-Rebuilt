using System.Numerics;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using PromeRotation.Rebuilt.Engine;

namespace Xaiver.Dalamud;

internal sealed class StatusWindow : Window
{
    private readonly Configuration configuration;
    private readonly XaiverAcrRegistry acrRegistry = new();

    public StatusWindow(Configuration configuration) : base("Xaiver — Read-only Preview")
    {
        this.configuration = configuration;
        Size = new Vector2(560, 390);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public override void Draw()
    {
        ImGui.TextUnformatted("Xaiver");
        ImGui.Separator();

        ImGui.TextWrapped("The Dalamud API 15 plugin shell is loaded. The offline resolver engine is linked into this plugin build.");
        ImGui.BulletText($"Engine contract: {typeof(CombatSnapshot).FullName}");
        ImGui.BulletText($"Default rotation provider: {configuration.DefaultRotationProvider}");
        ImGui.BulletText("Provider mode: built-in Xaiver provider selected; read-only preview only");

        if (configuration.ShowAdvancedDiagnostics)
        {
            ImGui.BulletText("Host combat snapshot: not connected");
            ImGui.BulletText($"Xaiver job catalog: {acrRegistry.Jobs.Count} jobs");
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
            ImGui.TextWrapped("Advanced diagnostics are hidden. Open Xaiver Settings to show them.");
        }

        ImGui.Spacing();
        ImGui.TextWrapped("This build is intentionally read-only. It does not read game memory, intercept packets, submit actions, or automate combat. A live adapter remains blocked pending a verified public host contract and an approved compatibility test environment.");
    }
}

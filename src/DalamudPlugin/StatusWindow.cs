using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.Dalamud;

internal sealed class StatusWindow : Window
{
    public StatusWindow() : base("PromeRotation Rebuilt — Read-only Preview")
    {
        Size = new Vector2(560, 360);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public override void Draw()
    {
        ImGui.TextUnformatted("PromeRotation Rebuilt");
        ImGui.Separator();

        ImGui.TextWrapped("The Dalamud API 15 plugin shell is loaded. The offline resolver engine is linked into this plugin build.");
        ImGui.BulletText($"Engine contract: {typeof(CombatSnapshot).FullName}");
        ImGui.BulletText("Host combat snapshot: not connected");
        ImGui.BulletText("ACR resolver registration: not enabled");
        ImGui.BulletText("Action submission: disabled");
        ImGui.BulletText("Movement commands: disabled");

        ImGui.Spacing();
        ImGui.TextWrapped("This build is intentionally read-only. It does not read game memory, intercept packets, submit actions, or automate combat. A live adapter remains blocked pending a verified public host contract and an approved compatibility test environment.");
    }
}

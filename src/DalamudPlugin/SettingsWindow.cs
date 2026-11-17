using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace Xaiver.Dalamud;

internal sealed class SettingsWindow : Window
{
    private readonly Configuration configuration;

    public SettingsWindow(Configuration configuration)
        : base("Xaiver Settings###XaiverSettings")
    {
        this.configuration = configuration;
        Size = new Vector2(420, 180);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public override void Draw()
    {
        ImGui.TextUnformatted("Display");
        ImGui.Separator();

        var showDiagnostics = configuration.ShowAdvancedDiagnostics;
        if (ImGui.Checkbox("Show advanced diagnostics", ref showDiagnostics))
        {
            configuration.ShowAdvancedDiagnostics = showDiagnostics;
            configuration.Save();
        }

        ImGui.TextWrapped("This setting only changes the information shown in Xaiver's read-only status window. It does not enable game control or automation.");
    }
}

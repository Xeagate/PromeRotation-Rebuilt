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
        Size = new Vector2(440, 210);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public override void Draw()
    {
        ImGui.TextUnformatted("Default rotation provider");
        ImGui.Separator();
        ImGui.TextUnformatted(configuration.DefaultRotationProvider.ToString());
        ImGui.TextWrapped("Xaiver's independently implemented built-in provider is selected by default. No third-party ACR source or binary is bundled.");
        ImGui.Spacing();

        ImGui.TextUnformatted("Display");
        ImGui.Separator();

        var showDiagnostics = configuration.ShowAdvancedDiagnostics;
        if (ImGui.Checkbox("Show advanced diagnostics", ref showDiagnostics))
        {
            configuration.ShowAdvancedDiagnostics = showDiagnostics;
            configuration.Save();
        }

        ImGui.TextWrapped("Job rotations and live host registration are not implemented yet. This setting only changes the information shown in Xaiver's read-only status window; it does not enable game control or automation.");
    }
}

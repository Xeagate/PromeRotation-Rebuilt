using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Glasswork.Dalamud;

namespace Xaiver.Dalamud;

internal sealed class SettingsWindow : Window
{
    private readonly Configuration configuration;
    private readonly GlassworkHost glasswork;

    public SettingsWindow(Configuration configuration, GlassworkHost glasswork)
        : base("XaiverRotation Settings###XaiverSettings")
    {
        this.configuration = configuration;
        this.glasswork = glasswork;
        Flags |= ImGuiWindowFlags.NoBackground;
        Size = new Vector2(440, 210);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public override void Draw()
    {
        var rounding = ImGui.GetStyle().WindowRounding;
        glasswork.DrawWindowBackground(rounding / glasswork.Scale, 0.75f, glasswork.Look.IsLight);
        ImGui.TextUnformatted("Default rotation provider");
        ImGui.Separator();
        ImGui.TextUnformatted(configuration.DefaultRotationProvider.ToString());
        ImGui.TextWrapped("XaiverRotation's independently implemented built-in provider is selected by default. No third-party ACR source or binary is bundled.");
        ImGui.Spacing();

        ImGui.TextUnformatted("Display");
        ImGui.Separator();

        var showDiagnostics = configuration.ShowAdvancedDiagnostics;
        if (ImGui.Checkbox("Show advanced diagnostics", ref showDiagnostics))
        {
            configuration.ShowAdvancedDiagnostics = showDiagnostics;
            configuration.Save();
        }

        ImGui.TextWrapped("An offline MCH semantic prototype exists; live host registration is not implemented. This setting only changes the information shown in XaiverRotation's read-only status window; it does not enable game control or automation.");
    }
}

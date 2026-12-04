using System.Numerics;
using Glasswork;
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
        SelectedLook = AppearanceCatalog.Resolve(configuration.Appearance);
        Size = new Vector2(440, 250);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    internal Look SelectedLook { get; private set; }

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

        if (ImGui.BeginCombo("Appearance", SelectedLook.Name))
        {
            try
            {
                foreach (var look in AppearanceCatalog.Looks)
                {
                    var selected = look == SelectedLook;
                    if (ImGui.Selectable(look.Name, selected) && !selected)
                    {
                        SelectedLook = look;
                        configuration.Appearance = look.Name;
                        configuration.Save();
                    }

                    if (selected)
                        ImGui.SetItemDefaultFocus();
                }
            }
            finally
            {
                ImGui.EndCombo();
            }
        }

        var showDiagnostics = configuration.ShowAdvancedDiagnostics;
        if (ImGui.Checkbox("Show advanced diagnostics", ref showDiagnostics))
        {
            configuration.ShowAdvancedDiagnostics = showDiagnostics;
            configuration.Save();
        }

        ImGui.TextWrapped("Start or stop the Machinist automatic rotation from the Combat tab.");
    }
}

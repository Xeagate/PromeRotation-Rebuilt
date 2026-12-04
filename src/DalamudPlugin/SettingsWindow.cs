using System;
using System.Numerics;
using Glasswork;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Glasswork.Dalamud;

namespace Xaiver.Dalamud;

internal sealed class SettingsWindow : Window
{
    private readonly Look[] appearances =
    [
        Look.NeutralDark(), Look.NeutralLight(),
        Look.Liquid(), Look.LiquidLight(),
        Look.Eorzea(), Look.EorzeaLight(),
        Look.Aurora(), Look.AuroraLight(),
        Look.Classic(), Look.ClassicLight(),
        Look.Minimal(), Look.MinimalLight(),
        Look.HighContrast(), Look.HighContrastLight(),
        Look.Retro(), Look.RetroLight(),
        Look.Catppuccin(), Look.CatppuccinLight(),
        Look.Nord(), Look.NordLight(),
        Look.ClearBlue(), Look.ClearBlueLight(),
        Look.ClearGrey(), Look.ClearGreyLight(),
        Look.ClearGreen(), Look.ClearGreenLight(),
        Look.ClearPink(), Look.ClearPinkLight(),
    ];

    private readonly Configuration configuration;
    private readonly GlassworkHost glasswork;

    public SettingsWindow(Configuration configuration, GlassworkHost glasswork)
        : base("XaiverRotation Settings###XaiverSettings")
    {
        this.configuration = configuration;
        this.glasswork = glasswork;
        Flags |= ImGuiWindowFlags.NoBackground;
        SelectedLook = Array.Find(appearances, look => look.Name == configuration.Appearance) ?? appearances[0];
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
                foreach (var look in appearances)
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

        ImGui.TextWrapped("An offline MCH semantic prototype exists; live host registration is not implemented. This setting only changes the information shown in XaiverRotation's read-only status window; it does not enable game control or automation.");
    }
}

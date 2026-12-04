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
        : base("XaiverRotation 設定###XaiverSettings")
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
        ImGui.TextUnformatted("預設循環提供者");
        ImGui.Separator();
        ImGui.TextUnformatted("Xaiver 內建循環");
        ImGui.TextWrapped("預設使用 XaiverRotation 自行實作的內建循環，不含第三方 ACR 原始碼或程式。");
        ImGui.Spacing();

        ImGui.TextUnformatted("顯示");
        ImGui.Separator();

        if (ImGui.BeginCombo("外觀", UiZhTw.LookName(SelectedLook.Name)))
        {
            try
            {
                foreach (var look in AppearanceCatalog.Looks)
                {
                    var selected = look == SelectedLook;
                    if (ImGui.Selectable(UiZhTw.LookName(look.Name), selected) && !selected)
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
        if (ImGui.Checkbox("顯示進階診斷", ref showDiagnostics))
        {
            configuration.ShowAdvancedDiagnostics = showDiagnostics;
            configuration.Save();
        }

        ImGui.TextWrapped("可在「戰鬥」頁啟動或停止機工士自動循環。");
    }
}

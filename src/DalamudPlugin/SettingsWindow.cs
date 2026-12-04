using System;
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

    internal Action? OpenControl { get; set; }
    internal Action? OpenShortcuts { get; set; }
    internal Look SelectedLook { get; private set; }

    public override void Draw()
    {
        var rounding = ImGui.GetStyle().WindowRounding;
        glasswork.DrawWindowBackground(rounding / glasswork.Scale, 0.75f, glasswork.Look.IsLight);
        if (!ImGui.BeginTabBar("XaiverSettingsTabs")) return;
        try
        {
            DrawTab("通用", DrawGeneral);
            DrawTab("顯示", DrawDisplay);
            DrawTab("小型控制", DrawQuickPanelSettings);
        }
        finally { ImGui.EndTabBar(); }
    }

    private void DrawGeneral()
    {
        ImGui.TextUnformatted("預設循環提供者");
        ImGui.Separator();
        ImGui.TextUnformatted("Xaiver 內建循環");
        ImGui.TextWrapped("預設使用 XaiverRotation 自行實作的內建循環，不含第三方 ACR 原始碼或程式。");
        ImGui.TextWrapped("請選取 PvE 敵對目標，再從「總覽」或「小型控制」啟動循環。");
        if (ImGui.Button("查看快捷列巨集")) OpenShortcuts?.Invoke();
    }

    private void DrawDisplay()
    {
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

    }

    private void DrawQuickPanelSettings()
    {
        var cooldown = configuration.QuickShowCooldown;
        var trace = configuration.QuickShowTrace;
        if (ImGui.Checkbox("顯示公共冷卻", ref cooldown))
        {
            configuration.QuickShowCooldown = cooldown;
            configuration.Save();
        }
        if (ImGui.Checkbox("顯示最近送出的技能", ref trace))
        {
            configuration.QuickShowTrace = trace;
            configuration.Save();
        }
        ImGui.TextWrapped("只調整小型控制的顯示，不會更動循環或技能開關。");
        if (ImGui.Button("開啟小型控制")) OpenControl?.Invoke();
    }

    private static void DrawTab(string title, Action draw)
    {
        if (!ImGui.BeginTabItem(title)) return;
        try { draw(); }
        finally { ImGui.EndTabItem(); }
    }
}

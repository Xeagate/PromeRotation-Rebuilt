using System;
using System.Numerics;
using Glasswork;
using Glasswork.Backend;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Glasswork.Dalamud;

namespace Xaiver.Dalamud;

internal sealed class SettingsWindow : Window
{
    private static readonly string[] NativeVariants = ["原版", "日間", "夜間"];
    private static readonly (uint Rgb, string Label)[] AccentChoices =
    [
        (0, "主題原色"),
        (0xBEA6F4, "薰衣草紫"),
        (0xEFB6C4, "玫瑰粉"),
        (0x9FD5A9, "薄荷綠"),
        (0xA3CBFA, "天際藍"),
    ];
    private readonly Configuration configuration;
    private readonly GlassworkHost glasswork;

    public SettingsWindow(Configuration configuration, GlassworkHost glasswork)
        : base("XaiverRotation 設定###XaiverSettings")
    {
        this.configuration = configuration;
        this.glasswork = glasswork;
        Flags |= ImGuiWindowFlags.NoBackground;
        SelectedLook = ResolveLook();
        Size = new Vector2(470, 440);
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(410, 400), MaximumSize = new Vector2(1050, 850) };
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    internal Action? OpenControl { get; set; }
    internal Action? OpenShortcuts { get; set; }
    internal Action<bool>? SetFloating { get; set; }
    internal Look SelectedLook { get; private set; }

    public override void Draw()
    {
        if ((Flags & ImGuiWindowFlags.NoBackground) != 0)
            XaiverWindowSurface.DrawGlass(glasswork, 0.75f);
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
        var native = configuration.UseNativeGlass;
        if (Gw.Toggle(ref native, "原版液態玻璃"u8))
        {
            configuration.UseNativeGlass = native;
            ApplyTheme();
        }
        if (native)
        {
            DrawNativeDisplay();
            return;
        }
        ImGui.TextWrapped("開啟後使用原版液態玻璃、折射與彈簧動態。關閉後會回到原本的整體配色。");
        ImGui.Separator();
        ImGui.TextUnformatted("戰鬥懸浮窗");
        var floating = configuration.FloatingControlVisible;
        if (ImGui.Checkbox("顯示懸浮窗", ref floating)) SetFloating?.Invoke(floating);
        ImGui.TextWrapped("可拖動狀態文字移動懸浮窗；關閉最後一個控制視窗會停止循環。");
        ImGui.Separator();
        ImGui.TextUnformatted("介面主題");
        if (ImGui.BeginTable("XaiverThemeModes", 3, ImGuiTableFlags.SizingStretchSame))
        {
            try
            {
                DrawMode("原版", AppearanceCatalog.Original);
                DrawMode("日間", AppearanceCatalog.Day);
                DrawMode("夜間", AppearanceCatalog.Night);
            }
            finally { ImGui.EndTable(); }
        }

        ImGui.Spacing();
        ImGui.TextUnformatted("整體配色");
        for (var i = 0; i < AccentChoices.Length; i++)
        {
            if (i > 0) ImGui.SameLine();
            DrawAccent(AccentChoices[i].Rgb, AccentChoices[i].Label);
        }
        ImGui.Spacing();

        var shown = SelectedLook.Name;
        if (ImGui.BeginCombo("Glasswork 外觀", UiZhTw.LookName(shown)))
        {
            try
            {
                foreach (var look in AppearanceCatalog.Looks)
                {
                    if (configuration.AppearanceVariant == AppearanceCatalog.Day && !look.IsLight ||
                        configuration.AppearanceVariant == AppearanceCatalog.Night && look.IsLight)
                        continue;
                    var selected = look.Name == shown;
                    if (ImGui.Selectable(UiZhTw.LookName(look.Name), selected) && !selected)
                    {
                        configuration.Appearance = look.Name;
                        ApplyTheme();
                    }
                    if (selected) ImGui.SetItemDefaultFocus();
                }
            }
            finally { ImGui.EndCombo(); }
        }
        var useGlass = configuration.UseGlassBackground;
        if (ImGui.Checkbox("使用半透明背景", ref useGlass))
        {
            configuration.UseGlassBackground = useGlass;
            configuration.Save();
        }
        if (ImGui.Button("恢復預設外觀"))
        {
            configuration.Appearance = "Neutral";
            configuration.AppearanceVariant = AppearanceCatalog.Original;
            configuration.AppearanceAccent = 0;
            configuration.UseGlassBackground = false;
            ApplyTheme();
        }
        ImGui.Separator();

        var showDiagnostics = configuration.ShowAdvancedDiagnostics;
        if (ImGui.Checkbox("顯示進階診斷", ref showDiagnostics))
        {
            configuration.ShowAdvancedDiagnostics = showDiagnostics;
            configuration.Save();
        }

    }

    private void DrawMode(string title, int mode)
    {
        ImGui.TableNextColumn();
        var selected = configuration.AppearanceVariant == mode ||
            (mode == AppearanceCatalog.Original && configuration.AppearanceVariant is not (AppearanceCatalog.Day or AppearanceCatalog.Night));
        if (selected)
        {
            ImGui.PushStyleColor(ImGuiCol.Button, SelectedLook.Accent.ToAbgr());
            ImGui.PushStyleColor(ImGuiCol.Text, SelectedLook.OnAccent.ToAbgr());
        }
        var clicked = ImGui.Button(title, new Vector2(-1, 30));
        if (selected) ImGui.PopStyleColor(2);
        if (clicked && !selected)
        {
            configuration.AppearanceVariant = mode;
            ApplyTheme();
        }
    }

    private void DrawAccent(uint rgb, string label)
    {
        ImGui.PushID(label);
        if (ImGui.InvisibleButton("##Accent", new Vector2(37, 37)) && configuration.AppearanceAccent != rgb)
        {
            configuration.AppearanceAccent = rgb;
            ApplyTheme();
        }
        var center = ImGui.GetItemRectMin() + new Vector2(18.5f);
        var draw = ImGui.GetWindowDrawList();
        var fill = rgb == 0 ? AppearanceCatalog.ResolveDisplay(configuration.Appearance, configuration.AppearanceVariant, 0).Accent : Color.FromHex(rgb);
        draw.AddCircleFilled(center, 11, fill.ToAbgr());
        if (configuration.AppearanceAccent == rgb)
        {
            draw.AddCircle(center, 15, SelectedLook.Label.ToAbgr(), 24, 2);
            var ink = Color.ContrastRatio(Color.White, fill) >= Color.ContrastRatio(Color.Black, fill)
                ? Color.White : Color.Black;
            draw.AddLine(center + new Vector2(-4, 0), center + new Vector2(-1, 3), ink.ToAbgr(), 2);
            draw.AddLine(center + new Vector2(-1, 3), center + new Vector2(5, -4), ink.ToAbgr(), 2);
        }
        if (ImGui.IsItemHovered())
        {
            ImGui.BeginTooltip();
            ImGui.TextUnformatted(label);
            ImGui.EndTooltip();
        }
        ImGui.PopID();
    }

    private void DrawNativeDisplay()
    {
        if (Gw.BeginSection("原版主題"u8))
        {
            try
            {
                ImGui.SetNextItemWidth(-1);
                var variant = configuration.AppearanceVariant;
                if (Gw.Segmented(ref variant, NativeVariants))
                {
                    configuration.AppearanceVariant = variant;
                    ApplyTheme();
                }
            }
            finally { Gw.EndSection(); }
        }

        if (Gw.BeginSection("戰鬥懸浮窗"u8))
        {
            try
            {
                var floating = configuration.FloatingControlVisible;
                if (Gw.Toggle(ref floating, "顯示懸浮窗"u8)) SetFloating?.Invoke(floating);
            }
            finally { Gw.EndSection(); }
        }

        ImGui.TextWrapped("原版模式使用官方 Liquid 材質。關閉此模式可繼續用自訂配色。");
    }

    private Look ResolveLook() => configuration.UseNativeGlass
        ? AppearanceCatalog.ResolveNative(configuration.AppearanceVariant)
        : AppearanceCatalog.ResolveDisplay(configuration.Appearance, configuration.AppearanceVariant, configuration.AppearanceAccent);

    private void ApplyTheme()
    {
        SelectedLook = ResolveLook();
        configuration.Save();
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
        try
        {
            if (!Plugin.UsesNativeGlass) { draw(); return; }
            var visible = XaiverWindowSurface.BeginRegion("##SettingsBody", new Vector2(0, 0), true, 0.38f);
            try { if (visible) draw(); }
            finally { ImGui.EndChild(); }
        }
        finally { ImGui.EndTabItem(); }
    }
}

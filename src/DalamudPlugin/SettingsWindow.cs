using System;
using System.Numerics;
using Glasswork;
using Glasswork.Backend;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Glasswork.Dalamud;
using PromeRotation.Rebuilt.Engine;

namespace Xaiver.Dalamud;

internal sealed class SettingsWindow : Window
{
    private static readonly string[] TargetPriorities = ["血量最高", "血量最低", "生命％最高", "生命％最低"];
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
    internal Action? OpenTimeline { get; set; }
    internal Action<bool>? SetFloating { get; set; }
    internal Action<bool>? ChangeTrainingMode { get; set; }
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
            DrawTab("詩人歌軸", DrawBardSongSettings);
        }
        finally { ImGui.EndTabBar(); }
    }

    private void DrawBardSongSettings()
    {
        ImGui.TextUnformatted("吟遊詩人：各首歌曲預計持續時間");
        ImGui.TextWrapped("設定每首歌唱了幾秒才換下一首，不是歌曲剩餘秒數。只有下一首歌已解鎖、開啟且可插技時才會換歌。");
        var plan = configuration.BardSongDurations;
        var minuet = plan.WanderersMinuet;
        var ballad = plan.MagesBallad;
        var paeon = plan.ArmysPaeon;
        var changed = ImGui.SliderInt("放浪神的小步舞曲（秒）", ref minuet,
            XaiverBardSongDurations.MinSeconds, XaiverBardSongDurations.MaxSeconds);
        changed |= ImGui.SliderInt("賢者的敘事謠（秒）", ref ballad,
            XaiverBardSongDurations.MinSeconds, XaiverBardSongDurations.MaxSeconds);
        changed |= ImGui.SliderInt("軍神的讚美歌（秒）", ref paeon,
            XaiverBardSongDurations.MinSeconds, XaiverBardSongDurations.MaxSeconds);
        if (ImGui.Button("還原預設歌軸"))
        {
            minuet = XaiverBardSongDurations.DefaultMinuet;
            ballad = XaiverBardSongDurations.DefaultBallad;
            paeon = XaiverBardSongDurations.DefaultPaeon;
            changed = true;
        }
        if (changed)
        {
            var normalized = new XaiverBardSongDurations(minuet, ballad, paeon).Normalize();
            configuration.BardMinuetSeconds = normalized.WanderersMinuet;
            configuration.BardBalladSeconds = normalized.MagesBallad;
            configuration.BardPaeonSeconds = normalized.ArmysPaeon;
            configuration.Save();
        }
        ImGui.TextWrapped("預設依序為 42、42、33 秒。下一首未完成冷卻時，會繼續唱目前的歌；若歌曲已結束，才從已可用的歌曲選擇。");
    }

    private void DrawGeneral()
    {
        ImGui.TextUnformatted("預設循環提供者");
        ImGui.Separator();
        ImGui.TextUnformatted("Xaiver 內建循環");
        ImGui.TextWrapped("預設使用 XaiverRotation 自行實作的內建循環，不含第三方 ACR 原始碼或程式。");
        ImGui.TextUnformatted("自動模式的選目標條件");
        var priority = (int)configuration.AutomaticTargetPriority - 1;
        if (priority is < 0 or > 3) priority = 0;
        ImGui.SetNextItemWidth(-1);
        if (Gw.Segmented(ref priority, TargetPriorities))
        {
            configuration.AutomaticTargetPriority = (XaiverTargetPriority)(priority + 1);
            configuration.Save();
        }
        ImGui.TextWrapped("自動只選已交戰的 PvE 敵人，不主動開怪。手動會依你自行切換的敵方目標執行循環。");
        ImGui.Separator();
        var training = configuration.TrainingMode;
        if (ImGui.Checkbox("練習模式：只提示、不代打", ref training)) ChangeTrainingMode?.Invoke(training);
        ImGui.TextWrapped("在戰鬥中由技能 HUD 顯示當下可用建議，不會送出技能。切換此設定會先停止循環；請重新選擇自動或手動選敵。");
        var trueNorth = configuration.UseTrueNorthForPositionals;
        if (ImGui.Checkbox("近戰：身位不符時使用真北", ref trueNorth))
        {
            configuration.UseTrueNorthForPositionals = trueNorth;
            configuration.Save();
        }
        if (ImGui.Button("查看快捷列巨集")) OpenShortcuts?.Invoke();
        ImGui.SameLine();
        if (ImGui.Button("開啟戰鬥時間軸")) OpenTimeline?.Invoke();
    }

    private void DrawDisplay()
    {
        var native = configuration.UseNativeGlass;
        if (Gw.Toggle(ref native, "液態玻璃"u8))
        {
            configuration.UseNativeGlass = native;
            ApplyTheme();
        }
        ImGui.TextWrapped("玻璃材質與配色可分開調整。想用原版 Liquid 配色，可選「流光」與「主題原色」。");
        ImGui.Separator();
        ImGui.TextUnformatted("戰鬥懸浮窗");
        var floating = configuration.FloatingControlVisible;
        if (ImGui.Checkbox("顯示懸浮窗", ref floating)) SetFloating?.Invoke(floating);
        var followTheme = configuration.FloatingFollowTheme;
        if (ImGui.Checkbox("懸浮窗跟隨介面主題", ref followTheme))
        {
            configuration.FloatingFollowTheme = followTheme;
            configuration.Save();
        }
        ImGui.TextWrapped("取消跟隨會保留原本的黑金紫晶。拖曳標題可移動；拖曳右下角可縮放。");
        ImGui.Separator();
        ImGui.TextUnformatted("介面主題");
        if (native)
        {
            ImGui.SetNextItemWidth(-1);
            var variant = configuration.AppearanceVariant;
            if (Gw.Segmented(ref variant, NativeVariants))
            {
                configuration.AppearanceVariant = variant;
                ApplyTheme();
            }
        }
        else if (ImGui.BeginTable("XaiverThemeModes", 3, ImGuiTableFlags.SizingStretchSame))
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

        DrawThemeSelector();

        var useGlass = configuration.UseGlassBackground;
        if (!native && ImGui.Checkbox("使用半透明背景", ref useGlass))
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

    private void DrawThemeSelector()
    {
        var group = AppearanceCatalog.GroupFor(configuration.Appearance);
        if (ImGui.BeginCombo("主題群組", group.Label))
        {
            try
            {
                foreach (var option in AppearanceCatalog.Groups)
                    if (ImGui.Selectable(option.Label, option == group) && option != group)
                    {
                        configuration.Appearance = AppearanceCatalog.SelectFamily(option.Presets[0], configuration.Appearance,
                            configuration.AppearanceVariant);
                        ApplyTheme();
                        group = option;
                    }
            }
            finally { ImGui.EndCombo(); }
        }

        if (group.Presets.Count > 1)
        {
            var selected = AppearanceCatalog.FamilyOf(SelectedLook.Name);
            if (ImGui.BeginCombo("組內樣式", UiZhTw.LookFamilyName(selected)))
            {
                try
                {
                    foreach (var preset in group.Presets)
                        if (ImGui.Selectable(UiZhTw.LookFamilyName(preset), preset == selected) && preset != selected)
                        {
                            configuration.Appearance = AppearanceCatalog.SelectFamily(preset, configuration.Appearance,
                                configuration.AppearanceVariant);
                            ApplyTheme();
                        }
                }
                finally { ImGui.EndCombo(); }
            }
        }
        ImGui.TextDisabled($"目前外觀：{UiZhTw.LookName(SelectedLook.Name)}");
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

    private Look ResolveLook() => configuration.UseNativeGlass
        ? AppearanceCatalog.ResolveNative(configuration.Appearance, configuration.AppearanceVariant, configuration.AppearanceAccent)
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
        var pressFeedback = configuration.ShowSkillPressFeedback;
        if (ImGui.Checkbox("顯示技能按下動畫", ref pressFeedback))
        {
            configuration.ShowSkillPressFeedback = pressFeedback;
            configuration.Save();
        }
        ImGui.TextWrapped("只調整顯示，不會代按滑鼠、鍵盤或更動技能施放。");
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

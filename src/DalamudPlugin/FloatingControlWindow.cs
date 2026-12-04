using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Glasswork.Backend;
using Glasswork.Dalamud;
using PromeRotation.Rebuilt.Engine;

namespace Xaiver.Dalamud;

internal sealed class FloatingControlWindow : Window
{
    private const string Title = "XaiverRotation";
    private static readonly string[] Modes = ["自動", "手動", "關閉"];
    private readonly Configuration configuration;
    private readonly CombatAutoRotation rotation;
    private readonly GlassworkHost glasswork;
    private readonly Action<bool> startRotation;
    private readonly Action openSettings;
    private readonly Action hide;

    internal FloatingControlWindow(Configuration configuration, CombatAutoRotation rotation, GlassworkHost glasswork,
        Action<bool> startRotation, Action openSettings, Action hide) : base(Title + "###XaiverFloatingControl")
    {
        this.configuration = configuration;
        this.rotation = rotation;
        this.glasswork = glasswork;
        this.startRotation = startRotation;
        this.openSettings = openSettings;
        this.hide = hide;
        var initial = Measure(configuration.FloatingControlCollapsed, 1, new Vector2(10));
        ApplyConstraints(initial);
        Size = SavedSize(initial, configuration.FloatingControlCollapsed);
        SizeCondition = ImGuiCond.Once;
        Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove |
                ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoBackground;
    }

    public override void Draw()
    {
        if ((Flags & ImGuiWindowFlags.NoBackground) != 0)
            XaiverWindowSurface.DrawGlass(glasswork, 0.87f);

        var collapsed = configuration.FloatingControlCollapsed;
        var layout = Measure(collapsed, glasswork.Scale, ImGui.GetStyle().WindowPadding);
        ApplyConstraints(layout);
        if (!ImGui.IsMouseDown(ImGuiMouseButton.Left) && !collapsed)
            SaveExpandedSize(layout);
        DrawHeader(collapsed, layout);
        if (collapsed || !IsOpen || configuration.FloatingControlCollapsed)
            return;

        var requested = (int)(!rotation.IsRunning ? XaiverFloatingMode.Off :
            rotation.AutomaticTargeting ? XaiverFloatingMode.Auto : XaiverFloatingMode.Manual);
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + layout.Gap);
        ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X);
        if (Gw.Segmented(ref requested, Modes))
        {
            var selected = (XaiverFloatingMode)requested;
            if (selected == XaiverFloatingMode.Off) rotation.Stop();
            else startRotation(selected == XaiverFloatingMode.Auto);
        }

        if (ImGui.IsItemHovered())
        {
            const string modesHelp = "自動選擇可用的敵對目標；手動使用你選取的目標。兩種模式都會施放循環技能，關閉才會停止。";
            Tooltip(rotation.IsRunning ? $"{rotation.Status}\n{modesHelp}" : modesHelp);
        }
    }

    private void DrawHeader(bool collapsed, XaiverFloatingLayout layout)
    {
        var native = Plugin.UsesNativeGlass;
        var scale = layout.Scale;
        const float fallbackHeight = 27f;
        var side = (native ? glasswork.Look.ControlHeightSmall : fallbackHeight) * scale;
        var actionWidth = 34 * scale;
        var settingsWidth = collapsed ? 0 : 54 * scale;
        var available = ImGui.GetContentRegionAvail().X;
        var title = layout.AvailableTitleWidth(available, side, settingsWidth, actionWidth, collapsed);

        var iconPosition = ImGui.GetCursorScreenPos() + new Vector2(0, (layout.HeaderHeight - side) * 0.5f);
        ImGui.Dummy(new Vector2(side, layout.HeaderHeight));
        if (Plugin.Textures.GetFromManifestResource(typeof(Plugin).Assembly, Plugin.BrandArtworkResource)
                .TryGetWrap(out var icon, out _))
            ImGui.GetWindowDrawList().AddImage(icon.Handle, iconPosition, iconPosition + new Vector2(side), Vector2.Zero, Vector2.One, 0xFFFFFFFFu);
        ImGui.SameLine(0, layout.Gap);

        HeaderButton(Title + "##Move", title);
        if (ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left))
            ImGui.SetWindowPos(ImGui.GetWindowPos() + ImGui.GetIO().MouseDelta);
        if (ImGui.IsItemHovered())
            Tooltip($"{rotation.Status}\n拖曳標題可移動；拖曳右下角可縮放。");

        if (!collapsed)
        {
            ImGui.SameLine(0, layout.Gap);
            if (HeaderButton("設定##Settings", settingsWidth)) openSettings();
        }

        ImGui.SameLine(0, layout.Gap);
        if (HeaderButton(collapsed ? "+##CollapseToggle" : "−##CollapseToggle", actionWidth))
        {
            if (!collapsed) SaveExpandedSize(layout);
            configuration.FloatingControlCollapsed = !collapsed;
            configuration.Save();
            var next = Measure(!collapsed, layout.Scale, ImGui.GetStyle().WindowPadding);
            ApplyConstraints(next);
            ImGui.SetWindowSize(SavedSize(next, !collapsed), ImGuiCond.Always);
        }
        if (ImGui.IsItemHovered()) Tooltip(collapsed ? "展開" : "縮小");
        ImGui.SameLine(0, layout.Gap);
        if (HeaderButton("×##Close", actionWidth)) hide();
        if (ImGui.IsItemHovered()) Tooltip("關閉懸浮窗");

        bool HeaderButton(string label, float width) => native
            ? Gw.Button(label, ButtonStyle.Glass, ButtonSize.Small, width: width / scale)
            : ImGui.Button(label, new Vector2(width, layout.HeaderHeight));
    }

    private XaiverFloatingLayout Measure(bool collapsed, float scale, Vector2 padding)
    {
        var look = glasswork.Look;
        return XaiverFloatingLayout.Measure(collapsed, scale, padding.X, padding.Y,
            Plugin.UsesNativeGlass ? look.ControlHeightSmall : 27, look.ControlHeight, look.MinHit);
    }

    private void ApplyConstraints(XaiverFloatingLayout layout) =>
        SizeConstraints = new WindowSizeConstraints { MinimumSize = layout.Minimum, MaximumSize = layout.Maximum };

    private Vector2 SavedSize(XaiverFloatingLayout layout, bool collapsed) =>
        collapsed ? layout.Default : layout.Clamp(new Vector2(
            configuration.FloatingExpandedWidth * layout.Scale, configuration.FloatingExpandedHeight * layout.Scale));

    private void SaveExpandedSize(XaiverFloatingLayout layout)
    {
        var pixels = layout.Clamp(ImGui.GetWindowSize());
        var size = pixels / layout.Scale;
        if (Math.Abs(configuration.FloatingExpandedWidth - size.X) < 1 &&
            Math.Abs(configuration.FloatingExpandedHeight - size.Y) < 1)
            return;
        configuration.FloatingExpandedWidth = size.X;
        configuration.FloatingExpandedHeight = size.Y;
        configuration.Save();
    }

    private static void Tooltip(string text)
    {
        ImGui.BeginTooltip();
        ImGui.TextUnformatted(text);
        ImGui.EndTooltip();
    }
}

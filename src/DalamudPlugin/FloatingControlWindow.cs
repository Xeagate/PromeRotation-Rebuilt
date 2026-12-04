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
        ApplySize(1);
        SizeCondition = ImGuiCond.Always;
        Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove |
                ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoBackground;
    }

    public override void Draw()
    {
        if ((Flags & ImGuiWindowFlags.NoBackground) != 0)
            XaiverWindowSurface.DrawGlass(glasswork, 0.87f);

        var collapsed = configuration.FloatingControlCollapsed;
        var scale = glasswork.Scale;
        ApplySize(scale);
        DrawHeader(collapsed, scale);
        if (collapsed || !IsOpen || configuration.FloatingControlCollapsed)
            return;

        var requested = (int)(!rotation.IsRunning ? XaiverFloatingMode.Off :
            rotation.AutomaticTargeting ? XaiverFloatingMode.Auto : XaiverFloatingMode.Manual);
        ImGui.SetNextItemWidth(-1);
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

    private void DrawHeader(bool collapsed, float scale)
    {
        var native = Plugin.UsesNativeGlass;
        const float fallbackHeight = 26f;
        var side = (native ? glasswork.Look.ControlHeightSmall : fallbackHeight) * scale;
        if (Plugin.Textures.GetFromManifestResource(typeof(Plugin).Assembly, Plugin.BrandArtworkResource)
                .TryGetWrap(out var icon, out _))
            ImGui.Image(icon.Handle, new Vector2(side));
        else
            ImGui.Dummy(new Vector2(side));
        ImGui.SameLine();

        HeaderButton(Title + "##Move", 120);
        if (ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left))
            ImGui.SetWindowPos(ImGui.GetWindowPos() + ImGui.GetIO().MouseDelta);
        if (ImGui.IsItemHovered())
            Tooltip(rotation.Status);

        if (!collapsed)
        {
            ImGui.SameLine();
            if (HeaderButton("設定##Settings", 58)) openSettings();
        }

        ImGui.SameLine();
        if (HeaderButton(collapsed ? ">##CollapseToggle" : "v##CollapseToggle", 42))
        {
            configuration.FloatingControlCollapsed = !collapsed;
            configuration.Save();
            ApplySize(scale);
        }
        if (ImGui.IsItemHovered()) Tooltip(collapsed ? "展開" : "縮小");
        ImGui.SameLine();
        if (HeaderButton("×##Close", 42)) hide();
        if (ImGui.IsItemHovered()) Tooltip("關閉懸浮窗");

        bool HeaderButton(string label, float width) => native
            ? Gw.Button(label, ButtonStyle.Glass, ButtonSize.Small, width: width)
            : ImGui.Button(label, new Vector2(width, fallbackHeight) * scale);
    }

    private void ApplySize(float scale) => Size = (configuration.FloatingControlCollapsed
        ? new Vector2(278, 46) : new Vector2(346, 88)) * scale;

    private static void Tooltip(string text)
    {
        ImGui.BeginTooltip();
        ImGui.TextUnformatted(text);
        ImGui.EndTooltip();
    }
}

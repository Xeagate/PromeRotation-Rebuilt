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
    private static readonly string[] Modes = ["自動", "手動", "關閉"];
    private readonly Configuration configuration;
    private readonly CombatAutoRotation rotation;
    private readonly GlassworkHost glasswork;
    private readonly Action startRotation;
    private readonly Action openSettings;
    private readonly Action hide;
    private readonly XaiverFloatingControlState mode = new();

    internal FloatingControlWindow(Configuration configuration, CombatAutoRotation rotation, GlassworkHost glasswork,
        Action startRotation, Action openSettings, Action hide) : base("Xaiver 懸浮窗###XaiverFloatingControl")
    {
        this.configuration = configuration;
        this.rotation = rotation;
        this.glasswork = glasswork;
        this.startRotation = startRotation;
        this.openSettings = openSettings;
        this.hide = hide;
        ApplySize();
        SizeCondition = ImGuiCond.Always;
        Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove |
                ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoBackground;
    }

    public override void Draw()
    {
        if ((Flags & ImGuiWindowFlags.NoBackground) != 0)
            XaiverWindowSurface.DrawGlass(glasswork, 0.87f);

        var collapsed = configuration.FloatingControlCollapsed;
        var selected = mode.VisibleMode(rotation.IsRunning);
        DrawHeader(collapsed, selected);
        if (collapsed || !IsOpen || configuration.FloatingControlCollapsed)
            return;

        var requested = (int)selected;
        ImGui.SetNextItemWidth(-1);
        if (Gw.Segmented(ref requested, Modes))
            mode.Select((XaiverFloatingMode)requested, rotation.IsRunning, startRotation, () => rotation.Stop());

        var blocked = !rotation.IsRunning ? CombatAutoRotation.StartBlockedReason(out _) : null;
        if (ImGui.IsItemHovered())
            Tooltip(blocked ?? (rotation.IsRunning ? rotation.Status : "手動與關閉都不會自動施放技能。"));
    }

    private void DrawHeader(bool collapsed, XaiverFloatingMode selected)
    {
        const float iconSize = 22f;
        if (Plugin.Textures.GetFromManifestResource(typeof(Plugin).Assembly, Plugin.BrandArtworkResource)
                .TryGetWrap(out var icon, out _))
            ImGui.Image(icon.Handle, new Vector2(iconSize));
        else
            ImGui.Dummy(new Vector2(iconSize));
        ImGui.SameLine();

        var header = collapsed ? "Xaiver 自動循環" : $"Xaiver 自動循環\n{Modes[(int)selected]}";
        ImGui.Button($"{header}##Move", new Vector2(collapsed ? 130 : 120, collapsed ? 24 : 36));
        if (ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left))
            ImGui.SetWindowPos(ImGui.GetWindowPos() + ImGui.GetIO().MouseDelta);
        if (ImGui.IsItemHovered())
            Tooltip(rotation.Status);

        if (!collapsed)
        {
            ImGui.SameLine();
            if (ImGui.Button("設定", new Vector2(44, 28))) openSettings();
        }

        ImGui.SameLine();
        if (ImGui.Button(collapsed ? ">##Expand" : "v##Collapse", new Vector2(24, 24)))
        {
            configuration.FloatingControlCollapsed = !collapsed;
            configuration.Save();
            ApplySize();
        }
        if (ImGui.IsItemHovered()) Tooltip(collapsed ? "展開" : "縮小");
        ImGui.SameLine();
        if (ImGui.Button("×##Close", new Vector2(24, 24))) hide();
        if (ImGui.IsItemHovered()) Tooltip("關閉懸浮窗");
    }

    private void ApplySize() => Size = configuration.FloatingControlCollapsed
        ? new Vector2(244, 44) : new Vector2(286, 94);

    private static void Tooltip(string text)
    {
        ImGui.BeginTooltip();
        ImGui.TextUnformatted(text);
        ImGui.EndTooltip();
    }
}

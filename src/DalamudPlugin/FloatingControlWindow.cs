using System;
using System.IO;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Glasswork.Dalamud;

namespace Xaiver.Dalamud;

internal sealed class FloatingControlWindow : Window
{
    private static readonly string IconPath = Path.Combine(
        Path.GetDirectoryName(typeof(Plugin).Assembly.Location) ?? AppContext.BaseDirectory, "XaiverRotation-Icon.png");
    private readonly CombatAutoRotation rotation;
    private readonly GlassworkHost glasswork;
    private readonly Action startRotation;
    private readonly Action openPanel;
    private readonly Action openSettings;
    private readonly Action hide;

    internal FloatingControlWindow(CombatAutoRotation rotation, GlassworkHost glasswork, Action startRotation,
        Action openPanel, Action openSettings, Action hide) : base("Xaiver 懸浮窗###XaiverFloatingControl")
    {
        this.rotation = rotation;
        this.glasswork = glasswork;
        this.startRotation = startRotation;
        this.openPanel = openPanel;
        this.openSettings = openSettings;
        this.hide = hide;
        Size = new Vector2(305, 95);
        SizeCondition = ImGuiCond.Always;
        Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize |
                ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoBackground;
    }

    public override void Draw()
    {
        var look = glasswork.Look;
        if ((Flags & ImGuiWindowFlags.NoBackground) != 0)
            glasswork.DrawWindowBackground(ImGui.GetStyle().WindowRounding / glasswork.Scale, 0.87f, look.IsLight);

        if (Plugin.Textures.GetFromFile(IconPath).TryGetWrap(out var icon, out _))
        {
            ImGui.Image(icon.Handle, new Vector2(25));
            ImGui.SameLine();
        }

        var state = rotation.IsRunning ? "循環中" : "已停止";
        if (rotation.IsRunning) ImGui.PushStyleColor(ImGuiCol.Text, look.Accent.ToAbgr());
        ImGui.Button($"{state}##Move", new Vector2(99, 26));
        if (ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left))
            ImGui.SetWindowPos(ImGui.GetWindowPos() + ImGui.GetIO().MouseDelta);
        if (rotation.IsRunning) ImGui.PopStyleColor();

        ImGui.SameLine();
        if (ImGui.Button("設定", new Vector2(57, 26))) openSettings();
        ImGui.SameLine();
        if (ImGui.Button("隱藏", new Vector2(57, 26)))
        {
            hide();
            return;
        }

        var blocked = CombatAutoRotation.StartBlockedReason(out _);
        if (ImGui.BeginTable("##FloatingButtons", 3, ImGuiTableFlags.SizingStretchSame))
        {
            try
            {
                ImGui.TableNextColumn();
                ImGui.BeginDisabled(rotation.IsRunning || blocked is not null);
                if (ImGui.Button(rotation.IsRunning ? "運作中" : "啟動", new Vector2(-1, 28))) startRotation();
                ImGui.EndDisabled();
                ImGui.TableNextColumn();
                if (ImGui.Button("小型控制", new Vector2(-1, 28))) openPanel();
                ImGui.TableNextColumn();
                ImGui.BeginDisabled(!rotation.IsRunning);
                if (ImGui.Button("停止", new Vector2(-1, 28))) rotation.Stop();
                ImGui.EndDisabled();
            }
            finally { ImGui.EndTable(); }
        }
    }
}

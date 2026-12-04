using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Interface.Windowing;
using Glasswork.Dalamud;
using PromeRotation.Rebuilt.Engine;

namespace Xaiver.Dalamud;

internal sealed class ControlWindow : Window
{
    private readonly Configuration configuration;
    private readonly CombatAutoRotation rotation;
    private readonly GlassworkHost glasswork;
    private readonly Action openWorkspace;
    internal Action? ToggleHud { get; set; }

    public ControlWindow(Configuration configuration, CombatAutoRotation rotation, GlassworkHost glasswork, Action openWorkspace)
        : base("Xaiver 小型控制###XaiverControlWindow")
    {
        this.configuration = configuration;
        this.rotation = rotation;
        this.glasswork = glasswork;
        this.openWorkspace = openWorkspace;
        Size = new Vector2(390, 275);
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(315, 235), MaximumSize = new Vector2(740, 570) };
        SizeCondition = ImGuiCond.FirstUseEver;
        Flags |= ImGuiWindowFlags.NoBackground;
    }

    public override void Draw()
    {
        glasswork.DrawWindowBackground(ImGui.GetStyle().WindowRounding / glasswork.Scale, 0.75f, glasswork.Look.IsLight);
        ControlWidgets.Header(rotation);
        ControlWidgets.GcdBar();
        ImGui.Spacing();
        ControlWidgets.DrawMode(rotation, configuration);
        ImGui.TextWrapped(rotation.Status);
        ImGui.Separator();
        ControlWidgets.DrawTrace(compact: true);
        if (ImGui.Button("主視窗")) openWorkspace();
        ImGui.SameLine();
        if (ImGui.Button("技能 HUD")) ToggleHud?.Invoke();
        ImGui.TextDisabled("關閉兩個控制視窗即可停止循環。");
    }
}

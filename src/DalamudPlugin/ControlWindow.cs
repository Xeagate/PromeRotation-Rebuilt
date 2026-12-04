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
    private readonly MachinistAutoRotation rotation;
    private readonly GlassworkHost glasswork;
    private readonly Action openWorkspace;

    public ControlWindow(Configuration configuration, MachinistAutoRotation rotation, GlassworkHost glasswork, Action openWorkspace)
        : base("Xaiver Control###XaiverControlWindow")
    {
        this.configuration = configuration;
        this.rotation = rotation;
        this.glasswork = glasswork;
        this.openWorkspace = openWorkspace;
        Size = new Vector2(365, 190);
        SizeCondition = ImGuiCond.FirstUseEver;
        Flags |= ImGuiWindowFlags.NoBackground;
    }

    public override void Draw()
    {
        glasswork.DrawWindowBackground(ImGui.GetStyle().WindowRounding / glasswork.Scale, 0.75f, glasswork.Look.IsLight);
        var job = XaiverRoleLab.Find(Plugin.ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0);
        var inCombat = Plugin.Condition[ConditionFlag.InCombat];
        var eligible = Plugin.ClientState.IsLoggedIn && !Plugin.ClientState.IsPvP;
        ImGui.TextUnformatted($"{job.Code ?? "No supported job"} · {(inCombat ? "In combat" : "Out of combat")}");
        ImGui.TextUnformatted(!eligible ? "Off · PvE client required" : job.Capability switch
        {
            XaiverJobCapability.ManualStart => rotation.IsRunning ? "Active · Machinist" : "Off · manual start",
            XaiverJobCapability.ReadOnly => "Read-only · action suggestions in Combat",
            XaiverJobCapability.Offline => "Offline · simulated suggestions in Job Lab",
            _ => "Off · current job not supported",
        });

        if (rotation.IsRunning)
        {
            if (ImGui.Button("Stop"))
                rotation.Stop();
            ImGui.SameLine();
            ImGui.TextUnformatted(rotation.AreaMode ? "Group mode" : "Single target");
        }
        else if (eligible && job.Capability == XaiverJobCapability.ManualStart)
        {
            var area = configuration.MachinistAreaMode;
            if (ImGui.Checkbox("Group mode", ref area))
            {
                configuration.MachinistAreaMode = area;
                configuration.Save();
            }

            ImGui.BeginDisabled(!inCombat);
            if (ImGui.Button("Start on current target"))
                rotation.Start(area);
            ImGui.EndDisabled();
        }

        if (rotation.IsRunning || job.Capability == XaiverJobCapability.ManualStart)
            ImGui.TextWrapped(rotation.Status);
        if (ImGui.Button("Open Xaiver workspace"))
            openWorkspace();
        ImGui.TextWrapped("Closing both Xaiver windows stops automatic rotation.");
    }
}

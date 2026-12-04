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
        : base("Xaiver 小型控制###XaiverControlWindow")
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
        ImGui.TextUnformatted($"{(job.Code is null ? "未選擇支援的職業" : UiZhTw.Label(job.Code))} · {(inCombat ? "戰鬥中" : "非戰鬥中")}");
        ImGui.TextUnformatted(!eligible ? "已停用・僅限 PvE" : job.Capability switch
        {
            XaiverJobCapability.ManualStart => rotation.IsRunning ? "運作中・機工士" : "已停止・可手動啟動",
            XaiverJobCapability.ReadOnly => "唯讀・在戰鬥頁查看技能建議",
            XaiverJobCapability.Offline => "離線・在職業實驗室查看模擬建議",
            _ => "已停用・目前職業不支援",
        });

        if (rotation.IsRunning)
        {
            if (ImGui.Button("停止"))
                rotation.Stop();
            ImGui.SameLine();
            ImGui.TextUnformatted(rotation.AreaMode ? "群怪模式" : "單體");
        }
        else if (eligible && job.Capability == XaiverJobCapability.ManualStart)
        {
            var area = configuration.MachinistAreaMode;
            if (ImGui.Checkbox("群怪模式", ref area))
            {
                configuration.MachinistAreaMode = area;
                configuration.Save();
            }

            ImGui.BeginDisabled(!inCombat);
            if (ImGui.Button("對目前目標啟動"))
                rotation.Start(area);
            ImGui.EndDisabled();
        }

        if (rotation.IsRunning || job.Capability == XaiverJobCapability.ManualStart)
            ImGui.TextWrapped(rotation.Status);
        if (ImGui.Button("開啟 Xaiver 主視窗"))
            openWorkspace();
        ImGui.TextWrapped("關閉兩個 Xaiver 控制視窗後，自動循環會停止。");
    }
}

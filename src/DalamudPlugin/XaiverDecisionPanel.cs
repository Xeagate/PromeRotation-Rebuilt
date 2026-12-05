using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace Xaiver.Dalamud;

internal static class XaiverDecisionPanel
{
    internal static void Draw(CombatAutoRotation rotation)
    {
        ImGui.TextUnformatted("循環判定・即時快照");
        var reason = CombatAutoRotation.StartBlockedReason();
        ImGui.TextWrapped(rotation.IsEnabled ? rotation.Status :
            reason ?? "環境條件已通過，等待手動啟動。");
        if (!rotation.IsEnabled && rotation.Status != "關閉" && rotation.Status != reason)
            ImGui.TextWrapped($"上次執行結果：{rotation.Status}");
        ImGui.Separator();
        var columns = ImGui.GetContentRegionAvail().X >= 555 ? 2 : 1;
        if (!ImGui.BeginTable("XaiverDecisionCards", columns, ImGuiTableFlags.SizingStretchSame))
            return;
        try
        {
            ImGui.TableNextColumn();
            using (var card = new DecisionCard("判定鏈", 224))
            {
                if (card.Visible)
                {
                    ControlWidgets.Header(rotation);
                    ImGui.BulletText($"模式已選擇：{UiZhTw.YesNo(rotation.IsEnabled)}；正在執行：{UiZhTw.YesNo(rotation.IsRunning)}");
                    ImGui.BulletText($"戰鬥中：{UiZhTw.YesNo(Plugin.Condition[ConditionFlag.InCombat])}");
                    var job = Plugin.ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0;
                    ImGui.BulletText($"已設定 PvE 預設：{UiZhTw.YesNo(Plugin.RotationEnabledFor(job))}");
                    ImGui.BulletText(reason is null ? "環境條件：通過" : $"環境條件：{reason}");
                    if (Plugin.IsTraining) ImGui.TextWrapped("練習模式：只顯示建議，不會施放技能。");
                    else if (Plugin.TimelineExecutor.Active && Plugin.TimelinePlayback.InProgress)
                        ImGui.TextWrapped("時間軸起手執行中，職業循環暫時等待。");
                }
            }
            ImGui.TableNextColumn();
            using (var card = new DecisionCard("技能佇列與施放時機", 188))
            {
                if (card.Visible) DrawTiming();
            }
        }
        finally { ImGui.EndTable(); }
        ImGui.Spacing();
        if (ImGui.CollapsingHeader("下一招與預計目標", ImGuiTreeNodeFlags.DefaultOpen))
            ControlWidgets.DrawNextAction(rotation);
        if (ImGui.CollapsingHeader("最近送出的技能", ImGuiTreeNodeFlags.DefaultOpen))
            ControlWidgets.DrawTrace(compact: false);
    }

    private static unsafe void DrawTiming()
    {
        var player = Plugin.ObjectTable.LocalPlayer;
        var manager = ActionManager.Instance();
        if (!Plugin.ClientState.IsLoggedIn || Plugin.ClientState.IsPvP || player is null ||
            manager == null)
        {
            ImGui.TextDisabled("目前沒有可讀取的 PvE 戰鬥資料。");
            return;
        }
        ControlWidgets.GcdBar();
        ImGui.BulletText($"遊戲技能佇列：{(manager->ActionQueued ? "有待執行技能" : "空")}");
        ImGui.BulletText($"詠唱中：{UiZhTw.YesNo((player.StatusFlags & StatusFlags.IsCasting) != 0)}");
        var animation = manager->AnimationLock;
        ImGui.BulletText(float.IsFinite(animation) ? $"動畫鎖：{MathF.Max(0, animation):F2} 秒" : "動畫鎖：—");
        ImGui.TextWrapped("佇列是遊戲讀值，不等於 Xaiver 的下一個動作。");
    }

    private readonly struct DecisionCard : IDisposable
    {
        internal DecisionCard(string label, float height)
        {
            ImGui.PushID(label);
            Visible = XaiverWindowSurface.BeginRegion("##Card", new Vector2(0, height), true, 0.48f);
            if (Visible)
            {
                ImGui.TextUnformatted(label);
                ImGui.Separator();
            }
        }

        internal bool Visible { get; }
        public void Dispose()
        {
            ImGui.EndChild();
            ImGui.PopID();
        }
    }
}

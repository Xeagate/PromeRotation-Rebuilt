using System.Collections.Generic;
using System.Numerics;
using Dalamud;
using Dalamud.Bindings.ImGui;
using Dalamud.Game;
using Dalamud.Interface.Windowing;
using Glasswork.Dalamud;
using PromeRotation.Rebuilt.Engine;
using GameAction = Lumina.Excel.Sheets.Action;

namespace Xaiver.Dalamud;

internal sealed class ActionTimelineWindow : Window
{
    private readonly GlassworkHost glasswork;
    private readonly XaiverCombatTimeline timeline;
    private readonly Dictionary<uint, string> categoryLabels = new();

    internal ActionTimelineWindow(GlassworkHost glasswork, XaiverCombatTimeline timeline)
        : base("Xaiver 戰鬥時間軸###XaiverCombatTimeline")
    {
        this.glasswork = glasswork;
        this.timeline = timeline;
        Flags |= ImGuiWindowFlags.NoBackground;
        Size = new Vector2(560, 420);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public override void Draw()
    {
        if ((Flags & ImGuiWindowFlags.NoBackground) != 0)
            XaiverWindowSurface.DrawGlass(glasswork, 0.75f);
        var snapshot = timeline.Snapshot();
        ImGui.TextUnformatted(snapshot.InCombat ? "目前戰鬥" : "最近一場戰鬥");
        ImGui.TextWrapped("時間從偵測到進入戰鬥起算。只記錄 Xaiver 已送出、客戶端接受的技能；最新在上，不等於已命中，也不包含手動施放、自動攻擊或被動效果。");
        if (snapshot.Entries.Count == 0)
        {
            ImGui.TextDisabled("目前沒有已送出的技能。");
            return;
        }

        if (!ImGui.BeginTable("XaiverCombatTimelineRows", 3, ImGuiTableFlags.RowBg | ImGuiTableFlags.ScrollY |
                ImGuiTableFlags.SizingStretchProp, ImGui.GetContentRegionAvail()))
            return;
        try
        {
            ImGui.TableSetupScrollFreeze(0, 1);
            ImGui.TableSetupColumn("經過時間");
            ImGui.TableSetupColumn("技能");
            ImGui.TableSetupColumn("類型");
            ImGui.TableHeadersRow();
            foreach (var entry in snapshot.Entries)
            {
                ImGui.TableNextRow();
                ImGui.TableSetColumnIndex(0);
                var elapsed = entry.ElapsedMilliseconds;
                ImGui.TextUnformatted($"{elapsed / 60_000:00}:{elapsed / 1_000 % 60:00}.{elapsed % 1_000:000}");
                ImGui.TableSetColumnIndex(1);
                ImGui.TextUnformatted(UiZhTw.Label(entry.Name));
                ImGui.TableSetColumnIndex(2);
                ImGui.TextUnformatted(ActionCategoryLabel(entry.Row));
            }
        }
        finally { ImGui.EndTable(); }
    }

    private string ActionCategoryLabel(uint row)
    {
        if (categoryLabels.TryGetValue(row, out var label)) return label;
        label = Plugin.DataManager.GetExcelSheet<GameAction>().TryGetRow(row, out var action)
            ? action.ActionCategory.RowId switch
            {
                2 => "法術",
                3 => "武器技",
                4 => "能力",
                _ => "其他",
            }
            : "未分類";
        categoryLabels[row] = label;
        return label;
    }
}

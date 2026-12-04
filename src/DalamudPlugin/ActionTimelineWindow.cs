using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Dalamud.Game.ClientState.Conditions;
using System.Numerics;
using Dalamud;
using Dalamud.Bindings.ImGui;
using Dalamud.Game;
using Dalamud.Interface.Windowing;
using Dalamud.Interface.ImGuiFileDialog;
using Glasswork.Dalamud;
using PromeRotation.Rebuilt.Engine;
using GameAction = Lumina.Excel.Sheets.Action;

namespace Xaiver.Dalamud;

internal sealed class ActionTimelineWindow : Window
{
    private readonly GlassworkHost glasswork;
    private readonly XaiverCombatTimeline timeline;
    private readonly XaiverTimelinePlayback playback;
    private string importStatus = "";
    private bool useBardSettings;
    private readonly FileDialogManager dialogs = new();
    private readonly Dictionary<uint, string> categoryLabels = new();

    internal ActionTimelineWindow(GlassworkHost glasswork, XaiverCombatTimeline timeline,
        XaiverTimelinePlayback playback)
        : base("Xaiver 戰鬥時間軸###XaiverCombatTimeline")
    {
        this.glasswork = glasswork;
        this.timeline = timeline;
        this.playback = playback;
        Flags |= ImGuiWindowFlags.NoBackground;
        Size = new Vector2(560, 420);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public override void Draw()
    {
        if ((Flags & ImGuiWindowFlags.NoBackground) != 0)
            XaiverWindowSurface.DrawGlass(glasswork, 0.75f);
        dialogs.Draw();
        if (!ImGui.BeginTabBar("XaiverTimelineTabs")) return;
        try
        {
            if (ImGui.BeginTabItem("時間軸規劃"))
            {
                try { DrawPlan(); } finally { ImGui.EndTabItem(); }
            }
            if (ImGui.BeginTabItem("戰鬥紀錄"))
            {
                try { DrawRecord(); } finally { ImGui.EndTabItem(); }
            }
        }
        finally { ImGui.EndTabBar(); }
    }

    private void DrawPlan()
    {
        ImGui.TextWrapped("支援 Prome PTL、傳統觸發軸及 Xaiver 編輯器 JSON。讀條條件只比對你目前選取的敵人。");
        ImGui.TextWrapped("已匯入的技能節點顯示提醒，不替你施放；詩人歌長節點只覆寫當場戰鬥的歌長。");
        if (ImGui.Button("匯入 JSON 檔"))
            dialogs.OpenFileDialog("選擇時間軸", ".json,.ptl", (accepted, path) =>
            {
                if (!accepted) return;
                try
                {
                    using var input = File.OpenRead(path);
                    if (input.Length is <= 0 or > XaiverPromeTimeline.MaxJsonChars)
                        throw new FormatException("檔案必須為不超過 1 MB 的 UTF-8 時間軸。");
                    var bytes = new byte[(int)input.Length];
                    input.ReadExactly(bytes);
                    LoadPlan(new UTF8Encoding(false, true).GetString(bytes));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DecoderFallbackException)
                { importStatus = "無法讀取檔案，請確認檔案可開啟且使用 UTF-8。"; }
                catch (FormatException ex) { importStatus = ex.Message; }
            });
        ImGui.SameLine();
        if (ImGui.Button("從剪貼簿載入 JSON")) LoadPlan(ImGui.GetClipboardText());
        if (importStatus.Length != 0) DrawCueText(importStatus);
        if (playback.Plan is not { } plan) return;
        DrawCueText($"{plan.Title}｜{plan.Format}｜{plan.CueCount} 個提示或職業節點");
        ImGui.TextDisabled($"職業：{(plan.Job == 0 ? "不限" : plan.Job.ToString())}　區域：{(plan.Territory == 0 ? "不限" : plan.Territory.ToString())}");
        if (plan.Warnings.Count > 0 && ImGui.TreeNode($"未支援的內容（{plan.Warnings.Count}）"))
        {
            foreach (var warning in plan.Warnings) DrawCueText(warning);
            ImGui.TreePop();
        }
        if (ImGui.TreeNode("瞭解規劃中的提示"))
        {
            // Sample only a bounded number of preview rows; all enabled cues still run.
            for (var i = 0; i < Math.Min(40, plan.Preview.Count); i++) DrawCueText($"• {CueLabel(plan.Preview[i])}");
            if (plan.Preview.Count > 40) ImGui.TextDisabled("此處只預覽前 40 個節點。");
            ImGui.TreePop();
        }
        if (!playback.IsArmed && XaiverTimelineObservation.Context().Job == 23)
            ImGui.Checkbox("允許這場戰鬥使用時間軸指定的詩人歌長", ref useBardSettings);
        if (playback.IsArmed)
        {
            if (ImGui.Button("停止規劃")) playback.Stop();
        }
        else if (ImGui.Button("預備下一場戰鬥"))
            playback.Arm(XaiverTimelineObservation.Context(), Plugin.Condition[ConditionFlag.InCombat], useBardSettings);
        ImGui.TextWrapped(playback.Status);
        if (playback.InProgress) ImGui.TextUnformatted($"當前時間　{FormatTime(playback.Elapsed)}");
        foreach (var cue in playback.Recent)
            DrawCueText($"{FormatTime(cue.At)}　{CueLabel(cue)}");
    }

    private void LoadPlan(string json)
    {
        try
        {
            var parsed = XaiverPromeTimeline.Parse(json);
            playback.Load(parsed);
            useBardSettings = false;
            importStatus = "載入成功。請先確認規劃再預備。";
        }
        catch (FormatException ex) { importStatus = ex.Message; }
    }

    internal static void DrawCueText(string text)
    {
        ImGui.PushTextWrapPos(0);
        try { ImGui.TextUnformatted(text); } finally { ImGui.PopTextWrapPos(); }
    }

    internal static string CueLabel(XaiverTimelineCue cue)
    {
        if (cue.ActionId == 0) return cue.Label;
        return Plugin.DataManager.GetExcelSheet<GameAction>(ClientLanguage.English).TryGetRow(cue.ActionId, out var row) && !row.IsPvP
            ? UiZhTw.Label(row.Name.ToString()) : $"{cue.Label}（技能 {cue.ActionId}）";
    }

    private static string FormatTime(long elapsed) =>
        $"{elapsed / 60_000:00}:{elapsed / 1_000 % 60:00}.{elapsed % 1_000:000}";

    private void DrawRecord()
    {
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

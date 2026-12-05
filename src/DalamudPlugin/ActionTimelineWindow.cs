using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Dalamud.Game.ClientState.Conditions;
using System.Numerics;
using Dalamud;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Dalamud.Interface.ImGuiFileDialog;
using XaiverRotation.Engine;
using GameAction = Lumina.Excel.Sheets.Action;

namespace Xaiver.Dalamud;

internal sealed class ActionTimelineWindow : Window
{
    private readonly XaiverAppearance appearance;
    private readonly XaiverCombatTimeline timeline;
    private readonly XaiverTimelinePlayback playback;
    private readonly CombatAutoRotation rotation;
    private readonly Configuration configuration;
    private string importStatus = "";
    private bool useBardSettings;
    private int previewGcdMs = 2500;
    private bool previewWarningsOnly;
    private bool auditUndoneOnly;
    private XaiverTimelinePlan? previewSource;
    private int cachedPreviewGcdMs;
    private IReadOnlyList<XaiverOpenerPreviewRow> previewRows = [];
    private List<XaiverTimelineExecutor.PreflightFinding>? preflight;
    private readonly FileDialogManager dialogs = new();
    private readonly Dictionary<uint, uint> categories = new();

    internal ActionTimelineWindow(XaiverAppearance appearance, XaiverCombatTimeline timeline,
        XaiverTimelinePlayback playback, CombatAutoRotation rotation, Configuration configuration)
        : base("Xaiver 戰鬥時間軸###XaiverCombatTimeline")
    {
        this.appearance = appearance;
        this.timeline = timeline;
        this.playback = playback;
        this.rotation = rotation;
        this.configuration = configuration;
        Flags |= ImGuiWindowFlags.NoBackground;
        Size = new Vector2(560, 420);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public override void Draw()
    {
        if ((Flags & ImGuiWindowFlags.NoBackground) != 0)
            XaiverWindowSurface.DrawGlass(appearance, 0.75f);
        dialogs.Draw();
        if (!ImGui.BeginTabBar("XaiverTimelineTabs")) return;
        try
        {
            if (ImGui.BeginTabItem("時間軸規劃"))
            {
                try { DrawPlan(); } finally { ImGui.EndTabItem(); }
            }
            if (ImGui.BeginTabItem("起手"))
            {
                try { DrawOpener(); } finally { ImGui.EndTabItem(); }
            }
            if (ImGui.BeginTabItem("離線預演"))
            {
                try { DrawOfflinePreview(); } finally { ImGui.EndTabItem(); }
            }
            if (ImGui.BeginTabItem("執行對照"))
            {
                try { DrawExecutionJournal(); } finally { ImGui.EndTabItem(); }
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
        ImGui.TextWrapped("支援 相容 PTL、傳統觸發軸及 Xaiver 編輯器 JSON。讀條條件只比對你目前選取的敵人。");
        ImGui.TextWrapped("停止、死亡、團滅或換區不會卸載時間軸。僅本次遊戲開啟期間保留；重開遊戲後不會自動載入。");
        if (ImGui.TreeNode("支援的職業節點"))
        {
            foreach (var node in XaiverTimelineJobNodes.Supported) DrawCueText($"{node.Label}（{node.Type}）：{node.Description}");
            ImGui.TreePop();
        }
        if (ImGui.Button("開啟 Xaiver 時間軸編輯器"))
        {
            try { XaiverPtlEditor.Open(); importStatus = "已請預設瀏覽器開啟離線編輯器；匯出後回此頁匯入。"; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception
                or InvalidOperationException)
            { importStatus = "無法開啟離線編輯器，請確認預設瀏覽器與檔案權限。"; }
        }
        if (ImGui.Button("匯入 JSON 檔"))
            dialogs.OpenFileDialog("選擇時間軸", ".json,.ptl", (accepted, path) =>
            {
                if (!accepted) return;
                try
                {
                    using var input = File.OpenRead(path);
                    if (input.Length is <= 0 or > XaiverTimelinePlan.MaxJsonChars)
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
        if (playback.Plan is not null)
        {
            ImGui.SameLine();
            if (ImGui.Button("卸載時間軸")) UnloadPlan();
        }
        if (importStatus.Length != 0) DrawCueText(importStatus);
        if (playback.Plan is not { } plan) return;
        DrawCueText($"已載入：{plan.Title}｜{plan.Format}｜{plan.CueCount} 個提示或職業節點");
        ImGui.TextDisabled($"職業：{(plan.Job == 0 ? "不限" : plan.Job.ToString())}　區域：{(plan.Territory == 0 ? "不限" : plan.Territory.ToString())}");
        if (plan.Warnings.Count > 0 && ImGui.TreeNode($"未支援的內容（{plan.Warnings.Count}）"))
        {
            foreach (var warning in plan.Warnings) DrawCueText(warning);
            ImGui.TreePop();
        }
        if (plan.Countdown.Count > 0 && ImGui.TreeNode(plan.ExecutesOpener ? "倒數起手動作" : "倒數手動清單（不自動播放）"))
        {
            foreach (var note in plan.Countdown)
                DrawCueText($"倒數剩 {note.RemainingMs / 1000d:0.###} 秒　{note.Label}");
            ImGui.TreePop();
        }
        if (ImGui.TreeNode("瞭解規劃中的提示"))
        {
            // Sample only a bounded number of preview rows; all enabled cues still run.
            for (var i = 0; i < Math.Min(40, plan.Preview.Count); i++)
            {
                var cue = plan.Preview[i];
                DrawCueText(plan.Format == "Xaiver 編輯器" ? $"{FormatTime(cue.At)}　{CueLabel(cue)}" : $"• {CueLabel(cue)}");
            }
            if (plan.Preview.Count > 40) ImGui.TextDisabled("此處只預覽前 40 個節點。");
            ImGui.TreePop();
        }
        if (plan.ExecutesOpener && ImGui.Button("檢查起手 ID")) RunPreflight(plan);
        if (!playback.IsArmed && XaiverTimelineObservation.Context().Job == 23)
            ImGui.Checkbox("允許這場戰鬥使用時間軸指定的詩人歌長", ref useBardSettings);
        if (playback.IsArmed || Plugin.TimelineExecutor.RetryPending)
        {
            if (ImGui.Button(Plugin.TimelineExecutor.RetryPending ? "取消自動重新預備" : "停止執行"))
            {
                if (plan.ExecutesOpener) rotation.Stop("已停止時間軸起手及自動循環。");
                Plugin.TimelineExecutor.Reset();
                playback.Stop();
            }
        }
        else if (ImGui.Button(plan.ExecutesOpener ? "預備下一場自動起手" : "預備下一場戰鬥"))
        {
            if (plan.ExecutesOpener && Plugin.IsTraining)
                importStatus = "練習模式不會提交技能；請先關閉練習模式。";
            else if ((!plan.ExecutesOpener || RunPreflight(plan)) &&
                     playback.Arm(XaiverTimelineObservation.Context(), Plugin.Condition[ConditionFlag.InCombat], useBardSettings) &&
                     plan.ExecutesOpener)
            {
                var area = rotation.IsEnabled ? rotation.AreaMode : Plugin.DefaultAreaFor(Plugin.ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0);
                rotation.Start(areaMode: area, automatic: rotation.AutomaticTargeting);
                if (rotation.IsEnabled)
                    Plugin.TimelineExecutor.Arm(plan);
                else
                    playback.Stop("無法啟動自動起手：請確認職業循環已啟用。");
            }
        }
        if (plan.ExecutesOpener && preflight is { Count: > 0 } report)
        {
            for (var i = 0; i < Math.Min(report.Count, 20); i++)
            {
                var finding = report[i];
                DrawCueText((XaiverOpenerValidation.BlocksArming(finding.Issue) ? "錯誤｜" : "提醒｜") + finding.Describe());
            }
            if (report.Count > 20) DrawCueText($"另有 {report.Count - 20} 項未列出。");
        }
        ImGui.TextWrapped(playback.Status);
        if (plan.ExecutesOpener && Plugin.TimelineExecutor.Status.Length != 0)
            DrawCueText(Plugin.TimelineExecutor.Status);
        if (playback.InProgress) ImGui.TextUnformatted($"當前時間　{FormatTime(playback.Elapsed)}");
        foreach (var cue in playback.Recent)
            DrawCueText($"{FormatTime(cue.At)}　{CueLabel(cue)}");
    }

    private bool RunPreflight(XaiverTimelinePlan plan)
    {
        preflight = null;
        try
        {
            var findings = XaiverTimelineExecutor.Preflight(plan);
            preflight = findings;
            var errors = findings.FindAll(row => XaiverOpenerValidation.BlocksArming(row.Issue)).Count;
            var warnings = findings.Count - errors;
            importStatus = errors > 0 ? $"發現 {errors} 項起手設定錯誤；修正並重新匯入後才能預備。"
                : warnings > 0 ? $"ID 檢查通過，有 {warnings} 項提醒。"
                : "起手 ID、技能類型與目標欄位檢查通過；冷卻與變招仍以實際戰鬥為準。";
            return errors == 0;
        }
        catch (Exception ex)
        {
            Plugin.Log.Warning(ex, "Xaiver opener preflight could not read game data.");
            importStatus = "無法讀取遊戲技能資料，起手尚未預備。";
            return false;
        }
    }

    private void LoadPlan(string json)
    {
        try
        {
            var parsed = XaiverTimelinePlan.Parse(json);
            StopOldOpener();
            playback.Load(parsed);
            preflight = null;
            useBardSettings = false;
            importStatus = "載入成功。請先確認規劃再預備。";
        }
        catch (FormatException ex) { importStatus = ex.Message; }
    }

    private void UnloadPlan()
    {
        StopOldOpener();
        playback.Unload();
        preflight = null;
        useBardSettings = false;
        importStatus = "已卸載時間軸，原始匯入檔不受影響。";
    }

    private void StopOldOpener()
    {
        if (playback.Plan?.ExecutesOpener == true && (playback.IsArmed || Plugin.TimelineExecutor.RetryPending))
            rotation.Stop("原時間軸的自動起手已停止。");
        Plugin.TimelineExecutor.Forget();
    }

    internal static void DrawCueText(string text)
    {
        ImGui.PushTextWrapPos(0);
        try { ImGui.TextUnformatted(text); } finally { ImGui.PopTextWrapPos(); }
    }

    internal static string CueLabel(XaiverTimelineCue cue)
    {
        if (cue.ActionId == 0) return cue.Label;
        return Plugin.DataManager.GetExcelSheet<GameAction>().TryGetRow(cue.ActionId, out var row) && !row.IsPvP
            ? XaiverLocalActionRows.DisplayName(row) : $"{cue.Label}（技能 {cue.ActionId}）";
    }

    private static string FormatTime(long elapsed) =>
        $"{elapsed / 60_000:00}:{elapsed / 1_000 % 60:00}.{elapsed % 1_000:000}";

    private void DrawOpener()
    {
        ImGui.TextUnformatted(XaiverInCombatOpener.MachinistTitle);
        ImGui.TextWrapped("這是內建進戰序列，不是時間軸匯入或倒數腳本。只在偵測到進戰後的前 5 秒內進入流程；每場一次。不符合等級、量譜或冷卻條件就走正常循環。");
        var current = rotation.MachinistOpenerStep;
        foreach (var step in XaiverInCombatOpener.MachinistSequence)
            ImGui.TextUnformatted($"{(current == step ? "下一步：" : "・")} {XaiverInCombatOpener.Label(step)}");
        ImGui.TextWrapped("標記是下一個內建步驟，不代表已施放。原生技能不可用時會回到一般循環。");
        ImGui.TextDisabled("其他職業目前維持既有的循環規則。");
    }

    private void DrawOfflinePreview()
    {
        ImGui.TextWrapped("把已載入的倒數、GCD 和 oGCD 放在同一張表。只檢查時間，不啟動循環、不讀取即時冷卻，也不向遊戲送出操作。");
        if (playback.Plan is not { } plan)
        {
            ImGui.TextDisabled("請先在「時間軸規劃」匯入起手 JSON。");
            return;
        }
        if (plan.OpenerActions.Count == 0)
        {
            ImGui.TextDisabled("這份檔案只有提示或 PTL 行為組，未宣告可執行的 Xaiver 起手技能。以下僅列提示。");
            foreach (var note in plan.Countdown) ImGui.TextWrapped($"{At(-note.RemainingMs)}　{note.Label}");
            foreach (var cue in plan.Preview) ImGui.TextWrapped($"{At(cue.At)}　{cue.Label}");
            return;
        }
        ImGui.SetNextItemWidth(-1);
        ImGui.SliderInt("##PreviewGcdMs", ref previewGcdMs, 1000, 3500, "最後一格預設 GCD：%d 毫秒");
        ImGui.Checkbox("只看可能卡 GCD 的項目", ref previewWarningsOnly);
        ImGui.TextWrapped("使用相鄰 GCD 的編排間距與預設 650 毫秒動畫鎖。最後一格才套用上述估計值。實際延遲、同步等級與技能鎖需實機確認。");
        if (!ReferenceEquals(previewSource, plan) || cachedPreviewGcdMs != previewGcdMs)
        {
            previewRows = XaiverOpenerPreview.Build(plan.OpenerActions, previewGcdMs);
            previewSource = plan;
            cachedPreviewGcdMs = previewGcdMs;
        }
        if (previewWarningsOnly && !System.Linq.Enumerable.Any(previewRows, x => x.Risk != XaiverOpenerPreviewRisk.None))
        {
            ImGui.TextDisabled("沒有符合估算警示的項目。");
            return;
        }
        if (!ImGui.BeginTable("XaiverPreviewRows", 4, ImGuiTableFlags.RowBg | ImGuiTableFlags.Resizable |
            ImGuiTableFlags.ScrollY, ImGui.GetContentRegionAvail())) return;
        try
        {
            ImGui.TableSetupScrollFreeze(0, 1);
            ImGui.TableSetupColumn("位置");
            ImGui.TableSetupColumn("時間");
            ImGui.TableSetupColumn("技能／物品");
            ImGui.TableSetupColumn("預演結果");
            ImGui.TableHeadersRow();
            foreach (var entry in previewRows)
            {
                if (previewWarningsOnly && entry.Risk == XaiverOpenerPreviewRisk.None) continue;
                var action = entry.Action;
                ImGui.TableNextRow();
                Cell(action.At < 0 ? "倒數" : $"GCD {action.Slot}／{(action.Kind == XaiverOpenerActionKind.Ability ? "oGCD" : "技能")}");
                Cell(At(action.At));
                Cell($"{action.Label}・#{action.Row}{(action.HighQuality ? " HQ" : "")}");
                var warning = entry.Risk switch
                {
                    XaiverOpenerPreviewRisk.MissingGcd => "找不到本格 GCD",
                    XaiverOpenerPreviewRisk.OverlappingLock => "與前一招的估算動畫鎖重疊",
                    XaiverOpenerPreviewRisk.WouldClipGcd => "可能卡 GCD",
                    XaiverOpenerPreviewRisk.ShortCycleLimit => "短 GCD 只估一插",
                    _ => "未發現時間衝突",
                };
                Cell(entry.EndEstimated ? $"{warning}（估算）" : warning);
            }
        }
        finally { ImGui.EndTable(); }
    }

    private void DrawExecutionJournal()
    {
        ImGui.TextWrapped("只記錄目前／上一場已預備時間軸。同步來自實際觀察，按時鐘觸發不等同讀條同步。客戶端接受的技能不等於已命中。");
        ImGui.Checkbox("只看等待、略過或異常", ref auditUndoneOnly);
        var rows = playback.Journal.Snapshot();
        if (rows.Count == 0)
        {
            ImGui.TextDisabled("尚無本次時間軸的同步或送出紀錄。");
            return;
        }
        if (!ImGui.BeginTable("XaiverTimelineExecutionJournal", 4, ImGuiTableFlags.RowBg |
            ImGuiTableFlags.Resizable | ImGuiTableFlags.ScrollY, ImGui.GetContentRegionAvail())) return;
        try
        {
            ImGui.TableSetupScrollFreeze(0, 1);
            ImGui.TableSetupColumn("項目");
            ImGui.TableSetupColumn("預定");
            ImGui.TableSetupColumn("觀察／判定");
            ImGui.TableSetupColumn("結果");
            ImGui.TableHeadersRow();
            foreach (var entry in rows)
            {
                if (auditUndoneOnly && entry.State is (XaiverTimelineJournalState.Synced or
                    XaiverTimelineJournalState.Nominal or XaiverTimelineJournalState.Accepted)) continue;
                ImGui.TableNextRow();
                Cell(entry.Row == 0 ? entry.Label : $"{entry.Label}・#{entry.Row}");
                Cell(At(entry.PlannedAt));
                Cell(entry.ObservedAt is { } seen ? At(seen) : "—");
                Cell(string.IsNullOrEmpty(entry.Detail) ? JournalLabel(entry.State) :
                    $"{JournalLabel(entry.State)}：{entry.Detail}");
            }
        }
        finally { ImGui.EndTable(); }
    }

    private static string JournalLabel(XaiverTimelineJournalState state) => state switch
    {
        XaiverTimelineJournalState.WaitingForAnchor => "等待同步",
        XaiverTimelineJournalState.Synced => "已同步",
        XaiverTimelineJournalState.Nominal => "按時鐘",
        XaiverTimelineJournalState.AnchorMissed => "錯過同步",
        XaiverTimelineJournalState.WaitingForTime => "等預定窗口",
        XaiverTimelineJournalState.ClientBusy => "客戶端忙碌",
        XaiverTimelineJournalState.AnimationLock => "等待動畫鎖",
        XaiverTimelineJournalState.Unavailable => "尚未就緒",
        XaiverTimelineJournalState.InvalidCondition => "條件不符",
        XaiverTimelineJournalState.MissingTarget => "目標未就緒",
        XaiverTimelineJournalState.WeaveWindow => "插技窗口不足",
        XaiverTimelineJournalState.Rejected => "遊戲未接受",
        XaiverTimelineJournalState.Accepted => "已送出",
        XaiverTimelineJournalState.Expired => "逾時略過",
        XaiverTimelineJournalState.MissingGcd => "缺少該格 GCD，略過",
        _ => "已停止",
    };

    private static string At(long milliseconds) => $"{(milliseconds < 0 ? "-" : "+")}{Math.Abs(milliseconds) / 1000d:0.000} 秒";

    private static void Cell(string text)
    {
        ImGui.TableNextColumn();
        ImGui.TextWrapped(text);
    }

    private void DrawRecord()
    {
        if (!XaiverPresentationOptions.ShowRecord(configuration.TimelineRecordCombatOnly,
            configuration.TimelineRecordActiveOnly, Plugin.Condition[ConditionFlag.InCombat], rotation.IsEnabled))
        {
            ImGui.TextWrapped("目前條件不顯示戰鬥紀錄。紀錄仍可累積；可在「設定 → 視窗與提示」調整，規劃與起手不受影響。");
            return;
        }

        var snapshot = timeline.Snapshot();
        ImGui.TextUnformatted(snapshot.InCombat ? "目前戰鬥" : "最近一場戰鬥");
        ImGui.TextWrapped("時間從偵測到進入戰鬥起算。只記錄 Xaiver 已送出、客戶端接受的技能；最新在上，不等於已命中，也不包含手動施放、自動攻擊或被動效果。");
        if (snapshot.Entries.Count == 0)
        {
            ImGui.TextDisabled("目前沒有已送出的技能。");
            return;
        }

        var recordRowHeight = (ImGui.GetTextLineHeightWithSpacing() + 4) *
            XaiverPresentationOptions.Scale(configuration.TimelineRecordRowScale);
        if (!configuration.TimelineRecordShowAbilities &&
            !System.Linq.Enumerable.Any(snapshot.Entries, entry =>
                XaiverPresentationOptions.IncludeRecordRow(ActionCategory(entry.Row), showAbilities: false)))
        {
            ImGui.TextDisabled("沒有符合顯示條件的紀錄。");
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
                var category = ActionCategory(entry.Row);
                if (!XaiverPresentationOptions.IncludeRecordRow(category, configuration.TimelineRecordShowAbilities)) continue;
                ImGui.TableNextRow(ImGuiTableRowFlags.None, recordRowHeight);
                ImGui.TableSetColumnIndex(0);
                var elapsed = entry.ElapsedMilliseconds;
                ImGui.TextUnformatted($"{elapsed / 60_000:00}:{elapsed / 1_000 % 60:00}.{elapsed % 1_000:000}");
                ImGui.TableSetColumnIndex(1);
                ImGui.TextUnformatted(UiZhTw.Label(entry.Name));
                ImGui.TableSetColumnIndex(2);
                ImGui.TextUnformatted(category switch
                {
                    2 => "法術",
                    3 => "武器技",
                    4 => "能力",
                    0 => "未分類",
                    _ => "其他",
                });
            }
        }
        finally { ImGui.EndTable(); }
    }

    private uint ActionCategory(uint row)
    {
        if (categories.TryGetValue(row, out var category)) return category;
        if (!Plugin.DataManager.GetExcelSheet<GameAction>().TryGetRow(row, out var action)) return 0;
        return categories[row] = action.ActionCategory.RowId;
    }
}

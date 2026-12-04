using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Interface.Textures;
using FFXIVClientStructs.FFXIV.Client.Game;
using PromeRotation.Rebuilt.Engine;
using GameAction = Lumina.Excel.Sheets.Action;

namespace Xaiver.Dalamud;

internal static class ControlWidgets
{
    private static readonly Dictionary<uint,uint> RecastRows = new();
    private static readonly Dictionary<uint,string> RecastReferences = new()
    {
        [19]="Fast Blade",[20]="Bootshine",[21]="Heavy Swing",[22]="True Thrust",[23]="Heavy Shot",[24]="Stone",
        [25]="Fire",[27]="Ruin",[28]="Ruin",[30]="Spinning Edge",[31]="Split Shot",[32]="Hard Slash",[33]="Malefic",
        [34]="Hakaze",[35]="Jolt",[37]="Keen Edge",[38]="Cascade",[39]="Slice",[40]="Dosis",[41]="Steel Fangs",[42]="Fire in Red",
    };

    public static void DrawMode(CombatAutoRotation rotation, Configuration config)
    {
        var job = XaiverRoleLab.Find(Plugin.ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0);
        var blocked = rotation.IsEnabled ? null : CombatAutoRotation.StartBlockedReason();
        var mayStart = blocked is null;
        var configured = Plugin.ClientState.IsLoggedIn && !Plugin.ClientState.IsPvP &&
            job.Capability == XaiverJobCapability.ManualStart && config.RotationEnabledFor(job.Row);
        var area = rotation.IsEnabled ? rotation.AreaMode : config.AreaFor(job.Row);
        ImGui.BeginDisabled(!configured || rotation.IsEnabled);
        if (ImGui.RadioButton("單體", !area) && area) config.SetAreaFor(job.Row, false);
        ImGui.SameLine();
        if (ImGui.RadioButton("群怪", area) && !area) config.SetAreaFor(job.Row, true);
        ImGui.EndDisabled();

        if (rotation.IsEnabled)
        {
            if (XaiverWindowSurface.ControlButton("停止循環")) rotation.Stop();
        }
        else
        {
            ImGui.BeginDisabled(!mayStart);
            if (XaiverWindowSurface.ControlButton("啟用手動選敵", primary: true)) rotation.Start(config.AreaFor(job.Row));
            ImGui.EndDisabled();
            if (blocked is not null) ImGui.TextWrapped(blocked);
        }
    }

    public static void Header(CombatAutoRotation rotation)
    {
        var job = XaiverRoleLab.Find(Plugin.ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0);
        var jobName = job.Code is null ? "未選職業" : $"{UiZhTw.Label(job.Code)}（{job.Code}）";
        var targetName = Plugin.TargetManager.Target?.Name.ToString() ?? "無目標";
        ImGui.TextUnformatted(jobName);
        ImGui.SameLine();
        ImGui.TextDisabled(Plugin.ClientState.IsPvP ? "PvP・已停用" :
            rotation.IsRunning ? (Plugin.IsTraining ? "練習中・只提示" : "循環執行中") : rotation.IsEnabled ? "已選模式・待戰鬥或目標" : Plugin.Condition[ConditionFlag.InCombat] ? "戰鬥中・待啟動" : "非戰鬥中");
        ImGui.TextWrapped($"目標：{targetName}");
    }

    public static void GcdBar()
    {
        if (!TryReadRecast(out var elapsed, out var total))
        {
            ImGui.TextDisabled("公共冷卻（GCD）：未取得");
            return;
        }
        var remain = Math.Clamp(total - elapsed, 0, total);
        XaiverWindowSurface.ResourceBar(Math.Clamp(elapsed / total, 0, 1),
            $"公共冷卻（GCD）　{remain:F2} / {total:F2} 秒");
    }

    private static unsafe bool TryReadRecast(out float elapsed, out float total)
    {
        elapsed = total = 0;
        if (!Plugin.ClientState.IsLoggedIn || Plugin.ClientState.IsPvP ||
            Plugin.ObjectTable.LocalPlayer is not { } actor ||
            !RecastReferences.TryGetValue(actor.ClassJob.RowId, out var baseline))
            return false;
        var job = actor.ClassJob.RowId;
        if (!RecastRows.TryGetValue(job, out var row))
        {
            uint baseClass = job switch { 19=>1, 20=>2, 21=>3, 22=>4, 23=>5, 24=>6, 25=>7, 27 or 28=>26, 30=>29, _=>job };
            foreach (var x in Plugin.DataManager.GetExcelSheet<GameAction>(ClientLanguage.English))
                if (!x.IsPvP && (x.ClassJob.RowId == job || x.ClassJob.RowId == baseClass) && x.Name.ToString() == baseline)
                {
                    if (row != 0) return false;
                    row = x.RowId;
                }
            if (row == 0) return false;
            RecastRows[job] = row;
        }
        var am = ActionManager.Instance();
        if (am == null) return false;
        var adjusted = am->GetAdjustedActionId(row);
        if (adjusted == 0) return false;
        total = am->GetRecastTime(ActionType.Action, adjusted);
        elapsed = am->IsRecastTimerActive(ActionType.Action,adjusted)
            ? am->GetRecastTimeElapsed(ActionType.Action, adjusted) : total;
        return float.IsFinite(total) && float.IsFinite(elapsed) && total > 0 && elapsed >= 0;
    }

    public static void DrawTrace(bool compact)
    {
        var playback = Plugin.TimelinePlayback;
        if (playback.InProgress && playback.LatestCue is { } cue && playback.Elapsed - cue.At is >= 0 and <= 4500)
            ActionTimelineWindow.DrawCueText($"時間軸：{ActionTimelineWindow.CueLabel(cue)}");
        if (Plugin.IsTraining)
        {
            ImGui.TextDisabled("練習模式・不會送出技能");
            if (Plugin.TrainingHint.Read(Environment.TickCount64) is { } hint)
            {
                var action = Plugin.DataManager.GetExcelSheet<GameAction>(ClientLanguage.English);
                if (action.TryGetRow(hint.Row, out var iconRow) && iconRow.Icon != 0 &&
                    Plugin.Textures.TryGetFromGameIcon(new GameIconLookup((uint)iconRow.Icon), out var icon) &&
                    icon.TryGetWrap(out var iconWrap, out _))
                {
                    ImGui.Image(iconWrap.Handle, new Vector2(compact ? 34f : 48f));
                    ImGui.SameLine();
                }
                ImGui.TextWrapped($"建議：{UiZhTw.Label(hint.Name)}");
            }
            else ImGui.TextDisabled("等待可用技能或戰鬥目標。");
            return;
        }
        var trace = Plugin.Trace.NewestFirst();
        if (trace.Count == 0)
        {
            ImGui.TextDisabled("尚未送出技能。");
            return;
        }
        var last = trace[0];
        var drawIcon = false;
        var sheet = Plugin.DataManager.GetExcelSheet<GameAction>(ClientLanguage.English);
        if (sheet.TryGetRow(last.Row, out var row) && row.Icon != 0 &&
            Plugin.Textures.TryGetFromGameIcon(new GameIconLookup((uint)row.Icon), out var texture) &&
            texture.TryGetWrap(out var wrap, out _))
        {
            var side = compact ? 34f : 48f;
            var feedback = Plugin.ShowsSkillPressFeedback
                ? XaiverSkillPressFrame.Sample(Environment.TickCount64, last.Tick) : default;
            if (feedback.Flash > 0)
            {
                var start = ImGui.GetCursorScreenPos();
                var size = new Vector2(side);
                // Reserve a stable box: only the icon moves a pixel or two, never the surrounding layout.
                ImGui.Dummy(size);
                var draw = ImGui.GetWindowDrawList();
                var inset = new Vector2(side * .045f * feedback.Press);
                var pressed = new Vector2(0, side * .035f * feedback.Press);
                draw.AddImage(wrap.Handle, start + inset + pressed, start + size - inset + pressed,
                    Vector2.Zero, Vector2.One, 0xFFFFFFFFu);
                var alpha = (uint)(190 * feedback.Flash) << 24;
                draw.AddRect(start, start + size, alpha | 0x00FFFFFFu, 4, ImDrawFlags.RoundCornersAll, 1.5f);
            }
            else ImGui.Image(wrap.Handle, new Vector2(side));
            drawIcon = true;
        }
        if (drawIcon) ImGui.SameLine();
        ImGui.BeginGroup();
        ImGui.TextDisabled("最近送出・不等於命中");
        ImGui.TextWrapped(UiZhTw.Label(last.Name));
        ImGui.EndGroup();
        if (!compact)
        {
            ImGui.Spacing();
            for (var i = 1; i < trace.Count; i++)
            {
                var entry = trace[i];
                var seconds = Math.Max(0, Environment.TickCount64 - entry.Tick) / 1000d;
                ImGui.BulletText($"{seconds:F1} 秒前　{UiZhTw.Label(entry.Name)}");
            }
        }
    }
}

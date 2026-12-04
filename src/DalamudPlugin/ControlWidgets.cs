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
        var eligible = Plugin.ClientState.IsLoggedIn && !Plugin.ClientState.IsPvP &&
                       job.Capability == XaiverJobCapability.ManualStart;
        var configured = eligible && config.RotationEnabledFor(job.Row);
        var mayStart = configured && TankAutoRotation.TryObserve(out _, out _, out _);
        var area = rotation.IsRunning ? rotation.AreaMode : config.AreaFor(job.Row);
        ImGui.BeginDisabled(!configured || rotation.IsRunning);
        if (ImGui.RadioButton("單體", !area) && area) config.SetAreaFor(job.Row, false);
        ImGui.SameLine();
        if (ImGui.RadioButton("群怪", area) && !area) config.SetAreaFor(job.Row, true);
        ImGui.EndDisabled();

        if (rotation.IsRunning)
        {
            if (ImGui.Button("停止循環", new Vector2(-1, 32))) rotation.Stop();
        }
        else
        {
            ImGui.BeginDisabled(!mayStart);
            if (ImGui.Button("對目前目標啟動", new Vector2(-1, 32))) rotation.Start(config.AreaFor(job.Row));
            ImGui.EndDisabled();
            if (!eligible)
                ImGui.TextDisabled("這個職業或目前內容沒有可啟動的循環。");
            else if (!configured)
                ImGui.TextDisabled("請先設定此職業的 PvE 預設。");
            else if (!mayStart)
                ImGui.TextDisabled("請進入 PvE 戰鬥並選取敵方目標。");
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
            rotation.IsRunning ? "循環啟用" : Plugin.Condition[ConditionFlag.InCombat] ? "戰鬥中・待啟動" : "非戰鬥中");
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
        ImGui.ProgressBar(Math.Clamp(elapsed / total,0,1), new Vector2(-1, 19),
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
            ImGui.Image(wrap.Handle, new Vector2(compact ? 34 : 48));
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

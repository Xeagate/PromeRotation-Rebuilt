using System;
using System.Collections.Generic;
using Dalamud.Game;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using PromeRotation.Rebuilt.Engine;
using GameAction = Lumina.Excel.Sheets.Action;

namespace Xaiver.Dalamud;

internal sealed class MachinistAutoRotation
{
    // The adjusted PvE action sits outside the MCH Job column in the Action sheet.
    private const uint ExcavatorRow = 36981;
    private const ulong NoExplicitTarget = 0xE000_0000;
    private const uint WildfireStatus = 861;
    private const uint BioblasterStatus = 1866;
    private const long StatusConfirmationMilliseconds = 1800;
    private static readonly string[] SkillNames =
    [
        "Split Shot", "Slug Shot", "Clean Shot", "Heated Split Shot", "Heated Slug Shot",
        "Heated Clean Shot", "Heat Blast", "Blazing Shot", "Hypercharge", "Drill",
        "Hot Shot", "Air Anchor", "Chain Saw", "Excavator", "Rook Autoturret", "Automaton Queen",
        "Gauss Round", "Double Check", "Ricochet", "Checkmate",
        "Wildfire", "Spread Shot", "Scattergun", "Auto Crossbow", "Bioblaster"
    ];

    private readonly Dictionary<string, uint> skills = new(StringComparer.Ordinal);
    private ulong targetId;
    private long nextAttempt;
    private bool usedWeave;
    private long wildfirePendingUntil;
    private long bioblasterPendingUntil;

    public bool AreaMode { get; private set; }

    public bool IsRunning => targetId != 0;
    public string Status { get; private set; } = "關閉";

    public void Start(bool areaMode)
    {
        if (GetCombatTarget() is not { } target)
        {
            Stop("請以機工士進入 PvE 戰鬥並選取敵方目標。");
            return;
        }

        try
        {
            skills.Clear();
            foreach (var action in Plugin.DataManager.GetExcelSheet<GameAction>(ClientLanguage.English))
            {
                if (action.IsPvP || (action.ClassJob.RowId != 31 && action.RowId != ExcavatorRow))
                    continue;
                var name = action.Name.ToString();
                if (action.RowId == ExcavatorRow && name != "Excavator")
                    throw new InvalidOperationException("Excavator action row changed.");
                if (Array.IndexOf(SkillNames, name) >= 0 && !skills.TryAdd(name, action.RowId))
                    throw new InvalidOperationException($"Ambiguous action: {name}.");
            }

            if (skills.Count != SkillNames.Length)
                throw new InvalidOperationException("Machinist skill rows are incomplete.");

            targetId = target.GameObjectId;
            nextAttempt = 0;
            usedWeave = false;
            wildfirePendingUntil = 0;
            bioblasterPendingUntil = 0;
            AreaMode = areaMode;
            Status = areaMode ? "已對選取的目標啟動群怪模式。" : "已啟動單體模式。";
        }
        catch (Exception ex)
        {
            Stop("無法驗證機工士技能資料。");
            Plugin.Log.Error(ex, "Could not arm Machinist automatic rotation.");
        }
    }

    public void Stop(string reason = "關閉")
    {
        targetId = 0;
        Status = reason;
    }

    public unsafe void Update()
    {
        if (!IsRunning)
            return;
        if (GetCombatTarget() is not { } target || target.GameObjectId != targetId)
        {
            Stop("戰鬥狀態、職業或目標已變更，自動循環已停止。");
            return;
        }

        var now = Environment.TickCount64;
        if (now < nextAttempt)
            return;
        nextAttempt = now + 100;

        var manager = ActionManager.Instance();
        if (manager == null || manager->ActionQueued ||
            !float.IsFinite(manager->AnimationLock) || manager->AnimationLock > 0)
            return;

        var gauge = Plugin.JobGauges.Get<MCHGauge>();
        var split = skills["Split Shot"];
        var adjustedSplit = manager->GetAdjustedActionId(split);
        if (adjustedSplit != split && adjustedSplit != skills["Heated Split Shot"])
            return;
        if (Plugin.ObjectTable.LocalPlayer is not { } player)
            return;
        var level = player.Level;
        if (manager->IsRecastTimerActive(ActionType.Action, adjustedSplit))
        {
            var remaining = manager->GetRecastTime(ActionType.Action, adjustedSplit) -
                manager->GetRecastTimeElapsed(ActionType.Action, adjustedSplit);
            if (!usedWeave && float.IsFinite(remaining) && remaining >= XaiverMachinistLivePolicy.MinimumWeaveSeconds)
                usedWeave = TryWeave(manager, gauge, level, remaining, now,
                    ReadOwnStatus(target, player.EntityId, WildfireStatus));
            return;
        }
        usedWeave = false;

        if (gauge.IsOverheated && level >= 35)
        {
            if (!XaiverMachinistLivePolicy.PreferAreaOverheat(AreaMode, level) ||
                !TryUse(manager, "Auto Crossbow", "Auto Crossbow", targetId))
                TryUse(manager, "Heat Blast", "Blazing Shot", targetId);
            return;
        }
        // AoE filler must not block a usable tool indefinitely.
        if (XaiverMachinistLivePolicy.CanApplyBioblaster(AreaMode, level,
                ReadOwnStatus(target, player.EntityId, BioblasterStatus) != 0, now < bioblasterPendingUntil) &&
            TryUse(manager, "Bioblaster", "Bioblaster", targetId, charged: level >= 94))
        {
            bioblasterPendingUntil = now + StatusConfirmationMilliseconds;
            return;
        }
        if ((level >= 4 && TryUse(manager, "Hot Shot", "Air Anchor", targetId)) ||
            (level >= 58 && TryUse(manager, "Drill", "Drill", targetId, charged: level >= 94)) ||
            (level >= 90 && TryUse(manager, "Chain Saw", "Excavator", targetId)))
            return;
        if (XaiverMachinistLivePolicy.PreferAreaFiller(AreaMode, level) &&
            TryUse(manager, "Spread Shot", "Scattergun", targetId))
            return;

        if (manager->Combo.Timer > 0)
        {
            var previous = manager->Combo.Action;
            if (level >= 26 && (previous == skills["Slug Shot"] || previous == skills["Heated Slug Shot"]))
            {
                if (TryUse(manager, "Clean Shot", "Heated Clean Shot", targetId)) return;
            }
            if (level >= 2 && (previous == split || previous == skills["Heated Split Shot"]))
            {
                if (TryUse(manager, "Slug Shot", "Heated Slug Shot", targetId)) return;
            }
        }
        TryUse(manager, "Split Shot", "Heated Split Shot", targetId);
    }

    private unsafe bool TryWeave(ActionManager* manager, MCHGauge gauge, int level,
        float remaining, long now, float wildfireRemaining)
    {
        var canHypercharge = level >= 35 && !gauge.IsOverheated && gauge.Heat is >= 50 and <= 100 &&
            GetReadyAction(manager, "Hypercharge", "Hypercharge", NoExplicitTarget, false) != 0;
        var canWildfire = !AreaMode && level >= 45 && wildfireRemaining == 0 &&
            GetReadyAction(manager, "Wildfire", "Wildfire", targetId, false) != 0;

        switch (XaiverMachinistLivePolicy.SelectBurstWeave(AreaMode, level, gauge.Heat,
                    gauge.IsOverheated, remaining, canWildfire, canHypercharge,
                    now < wildfirePendingUntil, wildfireRemaining))
        {
            case XaiverMachinistBurstDecision.HoldWeave:
                return false;
            case XaiverMachinistBurstDecision.ApplyWildfire:
                if (!TryUse(manager, "Wildfire", "Wildfire", targetId))
                    return false;
                wildfirePendingUntil = now + StatusConfirmationMilliseconds;
                return true;
            case XaiverMachinistBurstDecision.ActivateHypercharge:
                return TryUse(manager, "Hypercharge", "Hypercharge", NoExplicitTarget);
        }

        if (level >= 40 && !gauge.IsRobotActive && gauge.Battery is >= 80 and <= 100 &&
            TryUse(manager, "Rook Autoturret", "Automaton Queen", NoExplicitTarget))
            return true;
        if (canHypercharge &&
            TryUse(manager, "Hypercharge", "Hypercharge", NoExplicitTarget))
            return true;
        return (level >= 15 && TryUse(manager, "Gauss Round", "Double Check", targetId, charged: true)) ||
               (level >= 50 && TryUse(manager, "Ricochet", "Checkmate", targetId, charged: true));
    }

    private unsafe bool TryUse(ActionManager* manager, string baseName, string upgradeName, ulong target, bool charged = false)
    {
        var action = GetReadyAction(manager, baseName, upgradeName, target, charged);
        if (action == 0 || !Plugin.AllowsSkill(action) || !manager->UseAction(ActionType.Action, action, target))
            return false;

        var label = action == skills[baseName] ? baseName : upgradeName;
        Plugin.Trace.Accepted(action, label, Environment.TickCount64);
        Status = $"已送出：{UiZhTw.Label(label)}。";
        nextAttempt = Environment.TickCount64 + 600;
        return true;
    }

    private unsafe uint GetReadyAction(ActionManager* manager, string baseName, string upgradeName,
        ulong target, bool charged)
    {
        var baseRow = skills[baseName];
        var action = manager->GetAdjustedActionId(baseRow);
        if (!Plugin.AllowsSkill(baseRow, action)) return 0;
        if (action == 0 || (action != skills[baseName] && action != skills[upgradeName]))
            return 0;
        if (charged ? manager->GetCurrentCharges(action) == 0 : manager->IsRecastTimerActive(ActionType.Action, action))
            return 0;
        return manager->GetActionStatus(ActionType.Action, action, target, !charged) == 0 ? action : 0;
    }

    private static float ReadOwnStatus(IBattleNpc target, uint sourceId, uint statusId)
    {
        foreach (var status in target.StatusList)
            if (status.StatusId == statusId && status.SourceId == sourceId &&
                float.IsFinite(status.RemainingTime) && status.RemainingTime > 0)
                return status.RemainingTime;
        return 0;
    }

    private static IBattleNpc? GetCombatTarget()
    {
        if (!Plugin.ClientState.IsLoggedIn || Plugin.ClientState.IsPvP ||
            !Plugin.Condition[ConditionFlag.InCombat] ||
            Plugin.ObjectTable.LocalPlayer is not { ClassJob.RowId: 31, CurrentHp: > 0 })
            return null;

        return Plugin.TargetManager.Target is IBattleNpc { IsTargetable: true, CurrentHp: > 0 } target
            ? target : null;
    }
}

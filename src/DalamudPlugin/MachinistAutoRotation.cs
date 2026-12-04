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
    private const uint ReassembleRow = 2876;
    private const uint BarrelStabilizerRow = 7414;
    private const uint FullMetalFieldRow = 36982;
    private const ulong NoExplicitTarget = 0xE000_0000;
    private const uint WildfireStatus = 861;
    private const uint BioblasterStatus = 1866;
    private const uint ReassembledStatus = 851;
    private const uint HyperchargedStatus = 3864;
    private const uint FullMetalMachinistStatus = 3866;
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
    private long reassemblePendingUntil;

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
                if (action.IsPvP)
                    continue;
                var name = action.Name.ToString();
                // Validate newly connected action rows independently; their absence must not disable the job.
                var optionalName = action.RowId switch
                {
                    ReassembleRow => "Reassemble",
                    BarrelStabilizerRow => "Barrel Stabilizer",
                    FullMetalFieldRow => "Full Metal Field",
                    _ => null
                };
                if (optionalName != null)
                {
                    if (name == optionalName)
                        skills.TryAdd(name, action.RowId);
                    continue;
                }
                if (action.ClassJob.RowId != 31 && action.RowId != ExcavatorRow)
                    continue;
                if (action.RowId == ExcavatorRow && name != "Excavator")
                    throw new InvalidOperationException("Excavator action row changed.");
                if (Array.IndexOf(SkillNames, name) >= 0 && !skills.TryAdd(name, action.RowId))
                    throw new InvalidOperationException($"Ambiguous action: {name}.");
            }

            if (!Array.TrueForAll(SkillNames, skills.ContainsKey))
                throw new InvalidOperationException("Machinist skill rows are incomplete.");

            targetId = target.GameObjectId;
            nextAttempt = 0;
            usedWeave = false;
            wildfirePendingUntil = 0;
            bioblasterPendingUntil = 0;
            reassemblePendingUntil = 0;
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
        var freeHypercharge = ReadOwnStatus(player, player.EntityId, HyperchargedStatus) > 0;
        var fullMetalReady = ReadOwnStatus(player, player.EntityId, FullMetalMachinistStatus) > 0 &&
            ResolveAction(manager, "Barrel Stabilizer", "Full Metal Field", FullMetalFieldRow) != 0;
        var reassembled = ReadOwnStatus(player, player.EntityId, ReassembledStatus) > 0;
        var wildfireRemaining = ReadOwnStatus(target, player.EntityId, WildfireStatus);
        if (manager->IsRecastTimerActive(ActionType.Action, adjustedSplit))
        {
            var remaining = manager->GetRecastTime(ActionType.Action, adjustedSplit) -
                manager->GetRecastTimeElapsed(ActionType.Action, adjustedSplit);
            if (!usedWeave && float.IsFinite(remaining) && remaining >= XaiverMachinistLivePolicy.MinimumWeaveSeconds)
                usedWeave = TryWeave(manager, gauge, level, remaining, now,
                    wildfireRemaining, freeHypercharge, fullMetalReady, reassembled);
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
        if (XaiverMachinistLivePolicy.CanUseFullMetal(level, fullMetalReady, gauge.IsOverheated) &&
            TryUse(manager, "Barrel Stabilizer", "Full Metal Field", targetId, requiredRow: FullMetalFieldRow))
            return;

        // Spend Reassemble on a direct-hit tool, not Bioblaster.
        if (reassembled && TryDamageTool(manager, level))
            return;
        if (!reassembled && XaiverMachinistLivePolicy.CanApplyBioblaster(AreaMode, level,
                ReadOwnStatus(target, player.EntityId, BioblasterStatus) != 0, now < bioblasterPendingUntil) &&
            TryUse(manager, "Bioblaster", "Bioblaster", targetId, charged: level >= 94))
        {
            bioblasterPendingUntil = now + StatusConfirmationMilliseconds;
            return;
        }
        if (!reassembled && TryDamageTool(manager, level))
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

    private unsafe bool TryDamageTool(ActionManager* manager, int level) =>
        (level >= 96 && TryUse(manager, "Chain Saw", "Excavator", targetId, requiredRow: ExcavatorRow)) ||
        (level >= 4 && TryUse(manager, "Hot Shot", "Air Anchor", targetId)) ||
        (level >= 58 && TryUse(manager, "Drill", "Drill", targetId, charged: level >= 94)) ||
        (level >= 90 && TryUse(manager, "Chain Saw", "Excavator", targetId));

    private unsafe bool TryWeave(ActionManager* manager, MCHGauge gauge, int level,
        float remaining, long now, float wildfireRemaining, bool freeHypercharge, bool fullMetalReady, bool reassembled)
    {
        // Wildfire can count Full Metal Field before spending the free Overheat.
        var canOpenWildfire = level >= 100 && fullMetalReady && freeHypercharge && !reassembled;
        var canHypercharge = !reassembled && !fullMetalReady &&
            XaiverMachinistLivePolicy.CanSpendHeat(level, gauge.Heat, gauge.IsOverheated, freeHypercharge) &&
            GetReadyAction(manager, "Hypercharge", "Hypercharge", NoExplicitTarget, false) != 0;
        var canWildfire = !AreaMode && level >= 45 && wildfireRemaining == 0 &&
            GetReadyAction(manager, "Wildfire", "Wildfire", targetId, false) != 0;

        switch (XaiverMachinistLivePolicy.SelectBurstWeave(AreaMode, level, gauge.Heat,
                    gauge.IsOverheated, remaining, canWildfire, canHypercharge,
                    now < wildfirePendingUntil, wildfireRemaining, freeHypercharge,
                    canOpenWildfire))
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

        if (XaiverMachinistLivePolicy.CanUseBarrel(level, gauge.Heat, gauge.IsOverheated, freeHypercharge, fullMetalReady) &&
            TryUse(manager, "Barrel Stabilizer", "Barrel Stabilizer", NoExplicitTarget, requiredRow: BarrelStabilizerRow))
            return true;
        if (XaiverMachinistLivePolicy.CanPrepareTool(level, gauge.IsOverheated, reassembled,
                now < reassemblePendingUntil, IsDamageToolReadyForNextGcd(manager, level)) &&
            TryUse(manager, "Reassemble", "Reassemble", NoExplicitTarget, charged: level >= 84))
        {
            reassemblePendingUntil = now + StatusConfirmationMilliseconds;
            return true;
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

    private unsafe bool IsDamageToolReadyForNextGcd(ActionManager* manager, int level) =>
        (level >= 96 && IsToolReady(manager, "Chain Saw", "Excavator", requiredRow: ExcavatorRow)) ||
        (level >= 4 && IsToolReady(manager, "Hot Shot", "Air Anchor")) ||
        (level >= 58 && IsToolReady(manager, "Drill", "Drill", charged: level >= 94)) ||
        (level >= 90 && IsToolReady(manager, "Chain Saw", "Excavator"));

    private unsafe bool IsToolReady(ActionManager* manager, string baseName, string upgradeName,
        bool charged = false, uint requiredRow = 0)
    {
        var action = ResolveAction(manager, baseName, upgradeName, requiredRow);
        if (action == 0 || manager->GetActionStatus(ActionType.Action, action, targetId, false) != 0)
            return false;

        if (charged)
            return manager->GetCurrentCharges(action) > 0;

        // Split Shot establishes the live GCD group. Every other recast group has to be ready.
        // This is only a preview for Reassemble; the subsequent tool checks all recasts again.
        var gcdGroup = manager->GetRecastGroup((int)ActionType.Action,
            manager->GetAdjustedActionId(skills["Split Shot"]));
        return gcdGroup >= 0 &&
            IsToolGroupReady(manager, manager->GetRecastGroup((int)ActionType.Action, action), gcdGroup) &&
            IsToolGroupReady(manager, manager->GetAdditionalRecastGroup(ActionType.Action, action), gcdGroup);
    }

    private static unsafe bool IsToolGroupReady(ActionManager* manager, int group, int gcdGroup)
    {
        if (group < 0 || group == gcdGroup)
            return true;
        var recast = manager->GetRecastGroupDetail(group);
        return recast != null && !recast->IsActive;
    }

    private unsafe bool TryUse(ActionManager* manager, string baseName, string upgradeName, ulong target,
        bool charged = false, uint requiredRow = 0)
    {
        var action = GetReadyAction(manager, baseName, upgradeName, target, charged, requiredRow);
        if (action == 0 || !Plugin.AllowsSkill(action) || !manager->UseAction(ActionType.Action, action, target))
            return false;

        var label = action == skills[baseName] ? baseName : upgradeName;
        Plugin.Trace.Accepted(action, label, Environment.TickCount64);
        Status = $"已送出：{UiZhTw.Label(label)}。";
        nextAttempt = Environment.TickCount64 + 600;
        return true;
    }

    private unsafe uint GetReadyAction(ActionManager* manager, string baseName, string upgradeName,
        ulong target, bool charged, uint requiredRow = 0)
    {
        var action = ResolveAction(manager, baseName, upgradeName, requiredRow);
        if (action == 0)
            return 0;
        if (charged ? manager->GetCurrentCharges(action) == 0 : manager->IsRecastTimerActive(ActionType.Action, action))
            return 0;
        return manager->GetActionStatus(ActionType.Action, action, target, !charged) == 0 ? action : 0;
    }

    private unsafe uint ResolveAction(ActionManager* manager, string baseName, string upgradeName, uint requiredRow)
    {
        if (!skills.TryGetValue(baseName, out var baseRow))
            return 0;
        var action = manager->GetAdjustedActionId(baseRow);
        if (action == 0 || (requiredRow != 0 && action != requiredRow) ||
            (action != baseRow && (!skills.TryGetValue(upgradeName, out var upgradedRow) || action != upgradedRow)))
            return 0;
        return Plugin.AllowsSkill(baseRow, action) ? action : 0;
    }

    private static float ReadOwnStatus(IBattleChara target, uint sourceId, uint statusId)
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

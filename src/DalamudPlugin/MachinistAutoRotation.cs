using System;
using System.Collections.Generic;
using Dalamud.Game;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using GameAction = Lumina.Excel.Sheets.Action;

namespace Xaiver.Dalamud;

internal sealed class MachinistAutoRotation
{
    // The adjusted PvE action sits outside the MCH Job column in the Action sheet.
    private const uint ExcavatorRow = 36981;
    private static readonly string[] SkillNames =
    [
        "Split Shot", "Slug Shot", "Clean Shot", "Heated Split Shot", "Heated Slug Shot",
        "Heated Clean Shot", "Heat Blast", "Blazing Shot", "Hypercharge", "Drill",
        "Hot Shot", "Air Anchor", "Chain Saw", "Excavator"
    ];

    private readonly Dictionary<string, uint> skills = new(StringComparer.Ordinal);
    private ulong targetId;
    private long nextAttempt;

    public bool IsRunning => targetId != 0;
    public string Status { get; private set; } = "Off";

    public void Start()
    {
        if (GetCombatTarget() is not { } target)
        {
            Stop("Select a battle target while in PvE combat as Machinist.");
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
            Status = "Active on the current target.";
        }
        catch (Exception ex)
        {
            Stop("Could not verify the Machinist action table.");
            Plugin.Log.Error(ex, "Could not arm Machinist automatic rotation.");
        }
    }

    public void Stop(string reason = "Off")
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
            Stop("Stopped because combat, job, or target changed.");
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
        var level = Plugin.ObjectTable.LocalPlayer?.Level ?? 0;
        if (manager->IsRecastTimerActive(ActionType.Action, split))
        {
            if (level >= 35 && !gauge.IsOverheated && gauge.Heat >= 50)
                TryUse(manager, "Hypercharge", "Hypercharge", 0xE000_0000);
            return;
        }

        if (gauge.IsOverheated && level >= 35)
        {
            TryUse(manager, "Heat Blast", "Blazing Shot", targetId);
            return;
        }
        if ((level >= 90 && TryUse(manager, "Chain Saw", "Excavator", targetId)) ||
            (level >= 4 && TryUse(manager, "Hot Shot", "Air Anchor", targetId)) ||
            (level >= 58 && TryUse(manager, "Drill", "Drill", targetId)))
            return;

        if (manager->Combo.Timer > 0)
        {
            var previous = manager->Combo.Action;
            if (level >= 26 && (previous == skills["Slug Shot"] || previous == skills["Heated Slug Shot"]))
            {
                TryUse(manager, "Clean Shot", "Heated Clean Shot", targetId);
                return;
            }
            if (level >= 2 && (previous == split || previous == skills["Heated Split Shot"]))
            {
                TryUse(manager, "Slug Shot", "Heated Slug Shot", targetId);
                return;
            }
        }
        TryUse(manager, "Split Shot", "Heated Split Shot", targetId);
    }

    private unsafe bool TryUse(ActionManager* manager, string baseName, string upgradeName, ulong target)
    {
        var action = manager->GetAdjustedActionId(skills[baseName]);
        if ((action != skills[baseName] && action != skills[upgradeName]) ||
            manager->IsRecastTimerActive(ActionType.Action, action) ||
            manager->GetActionStatus(ActionType.Action, action, target) != 0 ||
            !manager->UseAction(ActionType.Action, action, target))
            return false;

        Status = $"Submitted {(action == skills[baseName] ? baseName : upgradeName)}.";
        nextAttempt = Environment.TickCount64 + 600;
        return true;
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

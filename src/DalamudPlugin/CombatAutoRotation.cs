using System;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Types;
using PromeRotation.Rebuilt.Engine;

namespace Xaiver.Dalamud;

/// <summary>One explicit PvE session at a time; job implementations never choose a new target.</summary>
internal sealed class CombatAutoRotation
{
    private readonly MachinistAutoRotation machinist = new();
    private readonly TankAutoRotation tank = new();
    private readonly RangedAutoRotation ranged = new();
    private readonly MeleeAutoRotation melee = new();
    private readonly CasterAutoRotation caster = new();
    private readonly HealerAutoRotation healer = new();
    private XaiverAutoRun session;
    private bool area;
    private bool waitingForTarget;
    private long nextAutoSelection;
    private IBattleNpc? activeEnemy;
    public bool AutomaticTargeting { get; private set; }
    private string status = "關閉";

    public bool IsRunning => session.IsValid;
    public bool AreaMode => area;
    public uint ActiveJob => session.Job;
    public string Status => waitingForTarget ? "等待目前模式可攻擊的 PvE 目標。" : IsRunning ? (session.Job == 31 ? (string.IsNullOrEmpty(machinist.BurstStatus) ? machinist.Status : $"{machinist.Status} {machinist.BurstStatus}") : session.Job is 23 or 38 ? ranged.Status : XaiverRoleLab.Find(session.Job).Role == "Melee" ? melee.Status : XaiverRoleLab.Find(session.Job).Role == "Caster" ? caster.Status : XaiverRoleLab.Find(session.Job).Role == "Healer" ? healer.Status : tank.Status) : status;

    internal static string? StartBlockedReason(out XaiverAutoRun candidate) =>
        StartBlockedReason(false, out candidate, out _);

    private static string? StartBlockedReason(bool automatic, out XaiverAutoRun candidate, out IBattleNpc? target)
    {
        candidate = default;
        target = null;
        if (!Plugin.ClientState.IsLoggedIn) return "尚未登入遊戲。";
        if (Plugin.ClientState.IsPvP) return "PvP 不支援自動循環。";
        if (Plugin.ObjectTable.LocalPlayer is not { CurrentHp: > 0 } player)
            return "無法取得存活的玩家角色。";
        var job = player.ClassJob.RowId;
        if (XaiverRoleLab.Find(job).Capability != XaiverJobCapability.ManualStart)
            return "此職業尚未支援自動循環。";
        if (!Plugin.RotationEnabledFor(job))
            return "此職業未設定 PvE 預設。";
        if (!Plugin.Condition[ConditionFlag.InCombat]) return "尚未進入戰鬥。請先手動攻擊目標，再按啟動。";
        target = XaiverTargetSelector.Select(player, automatic ? Plugin.AutoTargetPriority : XaiverTargetPriority.Manual, 0);
        if (target == null) return automatic ? "找不到已交戰的敵方目標；請先手動開戰。" :
            "請選取存活、可鎖定的敵方戰鬥目標。";
        candidate = new(player.ClassJob.RowId, player.GameObjectId, target.GameObjectId, Plugin.ClientState.TerritoryType);
        return candidate.IsValid ? null : "目前戰鬥資料不完整。";
    }

    public void Start(bool areaMode, bool automatic = false)
    {
        if (IsRunning)
        {
            AutomaticTargeting = automatic;
            nextAutoSelection = 0;
            return;
        }
        var reason = StartBlockedReason(automatic, out var candidate, out var current);
        if (reason is not null || current == null)
        {
            status = reason ?? "找不到可攻擊的目標。";
            return;
        }

        Plugin.Trace.Clear();
        area = areaMode;
        if (candidate.Job == 31)
        {
            machinist.Start(areaMode, current);
            if (!machinist.IsRunning)
            {
                status = machinist.Status;
                return;
            }
        }
        else if (candidate.Job is 23 or 38)
        {
            if (!ranged.Start(candidate.Job))
            {
                status = ranged.Status;
                return;
            }
        }
        else if (XaiverRoleLab.Find(candidate.Job).Role == "Melee")
        {
            if (!melee.Start(candidate.Job, areaMode))
            {
                status = melee.Status;
                return;
            }
        }
        else if (XaiverRoleLab.Find(candidate.Job).Role == "Caster")
        {
            if (!caster.Start(candidate.Job, areaMode))
            {
                status = caster.Status;
                return;
            }
        }
        else if (XaiverRoleLab.Find(candidate.Job).Role == "Healer")
        {
            if (!healer.Start(candidate.Job, areaMode))
            {
                status = healer.Status;
                return;
            }
        }
        else if (!tank.Start(candidate.Job, areaMode))
        {
            status = tank.Status;
            return;
        }
        session = candidate;
        AutomaticTargeting = automatic;
        activeEnemy = current;
        nextAutoSelection = 0;
        waitingForTarget = false;
    }

    public void RequestAstrologianCard()
    {
        if (IsRunning && session.Job == 33)
            healer.RequestAstrologianCard();
    }

    public void Stop(string reason = "關閉")
    {
        session = default;
        activeEnemy = null;
        nextAutoSelection = 0;
        waitingForTarget = false;
        AutomaticTargeting = false;
        machinist.Stop(reason);
        tank.Stop(reason);
        ranged.Stop(reason);
        melee.Stop(reason);
        caster.Stop(reason);
        healer.Stop(reason);
        status = reason;
    }

    public void Update()
    {
        if (!IsRunning)
            return;
        if (!Plugin.RotationEnabledFor(session.Job))
        {
            Stop("此職業的 PvE 預設已停用，自動循環已停止。");
            return;
        }
        if (!Plugin.ClientState.IsLoggedIn || Plugin.ClientState.IsPvP || !Plugin.Condition[ConditionFlag.InCombat] ||
            Plugin.ObjectTable.LocalPlayer is not { CurrentHp: > 0 } actor ||
            actor.GameObjectId != session.Actor || actor.ClassJob.RowId != session.Job ||
            Plugin.ClientState.TerritoryType != session.Territory)
        {
            Stop("角色、區域或戰鬥狀態已變更，自動循環已停止。");
            return;
        }

        var now = Environment.TickCount64;
        if (!AutomaticTargeting)
            activeEnemy = XaiverTargetSelector.Select(actor, XaiverTargetPriority.Manual, session.Target);
        else if (now >= nextAutoSelection || activeEnemy is { CurrentHp: 0 })
        {
            nextAutoSelection = now + 350;
            // Keep a confirmed Wildfire/mudra sequence together unless its target is no longer eligible.
            var keepTarget = session.Job == 31 && machinist.KeepTargetForWildfire ||
                             session.Job == 30 && melee.KeepTargetForMudra;
            if (!keepTarget || activeEnemy is not { } existing || !XaiverTargetSelector.CanContinueAuto(actor, existing))
                activeEnemy = XaiverTargetSelector.Select(actor, Plugin.AutoTargetPriority, session.Target);
        }

        if (activeEnemy is not { IsTargetable: true, CurrentHp: > 0 } target ||
            (AutomaticTargeting && !XaiverTargetSelector.CanContinueAuto(actor, target)))
        {
            waitingForTarget = true;
            return;
        }
        waitingForTarget = false;
        session = session with { Target = target.GameObjectId };

        if (session.Job == 31)
        {
            machinist.Update(actor, target);
            if (!machinist.IsRunning)
                Stop(machinist.Status);
        }
        else if (session.Job is 23 or 38)
        {
            ranged.Update(area, target);
        }
        else if (XaiverRoleLab.Find(session.Job).Role == "Melee")
        {
            melee.Update(actor!, target!);
            if (melee.IsHalted) Stop(melee.Status);
        }
        else if (XaiverRoleLab.Find(session.Job).Role == "Caster")
        {
            caster.Update(actor!, target!);
        }
        else if (XaiverRoleLab.Find(session.Job).Role == "Healer")
        {
            healer.Update(actor!, target!);
        }
        else
        {
            tank.Update(actor!, target!);
        }
    }
}

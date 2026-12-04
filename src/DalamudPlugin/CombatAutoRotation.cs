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
    private string status = "關閉";

    public bool IsRunning => session.IsValid;
    public bool AreaMode => area;
    public uint ActiveJob => session.Job;
    public string Status => IsRunning ? (session.Job == 31 ? (string.IsNullOrEmpty(machinist.BurstStatus) ? machinist.Status : $"{machinist.Status} {machinist.BurstStatus}") : session.Job is 23 or 38 ? ranged.Status : XaiverRoleLab.Find(session.Job).Role == "Melee" ? melee.Status : XaiverRoleLab.Find(session.Job).Role == "Caster" ? caster.Status : XaiverRoleLab.Find(session.Job).Role == "Healer" ? healer.Status : tank.Status) : status;

    internal static string? StartBlockedReason(out XaiverAutoRun candidate)
    {
        candidate = default;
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
        if (Plugin.TargetManager.Target is not IBattleNpc { IsTargetable: true, CurrentHp: > 0 })
            return "請選取存活、可鎖定的戰鬥目標。";
        return XaiverPveTarget.TryObserve(out candidate, out _, out _) ? null : "遊戲未將目前目標判定為可攻擊的敵方。";
    }

    public void Start(bool areaMode)
    {
        if (IsRunning)
            return;
        var reason = StartBlockedReason(out var candidate);
        if (reason is not null)
        {
            status = reason;
            return;
        }

        Plugin.Trace.Clear();
        area = areaMode;
        if (candidate.Job == 31)
        {
            machinist.Start(areaMode);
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
    }

    public void RequestAstrologianCard()
    {
        if (IsRunning && session.Job == 33)
            healer.RequestAstrologianCard();
    }

    public void Stop(string reason = "關閉")
    {
        session = default;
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
        // TryObserve rejects PvP, missing actor/target, and out-of-combat conditions.
        if (!XaiverPveTarget.TryObserve(out var current, out var actor, out var target) ||
            !session.CanContinue(current, true, false, true))
        {
            Stop("角色、目標、區域或戰鬥狀態已變更，自動循環已停止。");
            return;
        }

        if (session.Job == 31)
        {
            machinist.Update();
            if (!machinist.IsRunning)
                Stop(machinist.Status);
        }
        else if (session.Job is 23 or 38)
        {
            ranged.Update(area);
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

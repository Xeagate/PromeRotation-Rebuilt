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
    public string Status => IsRunning ? (session.Job == 31 ? machinist.Status : session.Job is 23 or 38 ? ranged.Status : XaiverRoleLab.Find(session.Job).Role == "Melee" ? melee.Status : XaiverRoleLab.Find(session.Job).Role == "Caster" ? caster.Status : XaiverRoleLab.Find(session.Job).Role == "Healer" ? healer.Status : tank.Status) : status;

    public void Start(bool areaMode)
    {
        if (IsRunning)
            return;
        if (!TankAutoRotation.TryObserve(out var candidate, out _, out _))
        {
            status = "請以支援的職業進入 PvE 戰鬥並選取可攻擊的目標。";
            return;
        }
        if (XaiverRoleLab.Find(candidate.Job).Capability != XaiverJobCapability.ManualStart)
        {
            status = "這個職業尚未支援自動循環。";
            return;
        }

        if (!Plugin.RotationEnabledFor(candidate.Job))
        {
            status = "此職業未設定 PvE 預設，自動循環尚未啟用。";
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
        // TryObserve rejects PvP, missing actor/target, and out-of-combat conditions.
        if (!TankAutoRotation.TryObserve(out var current, out var actor, out var target) ||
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

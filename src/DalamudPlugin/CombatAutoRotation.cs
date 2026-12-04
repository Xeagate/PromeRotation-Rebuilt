using System;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Objects.SubKinds;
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
    private readonly XaiverFloatingControlState mode = new();
    private (uint Job, ulong Actor, uint Territory) armed;
    private long nextInitialTargetCheck;
    public XaiverFloatingMode SelectedMode => mode.Selected;
    public bool AutomaticTargeting => SelectedMode == XaiverFloatingMode.Auto;
    public bool IsEnabled => mode.IsEnabled;
    private string status = "關閉";

    public bool IsRunning => session.IsValid;
    public bool AreaMode => area;
    public uint ActiveJob => IsEnabled ? armed.Job : 0;
    public string Status => waitingForTarget ? "等待目前模式可攻擊的 PvE 目標。" : IsRunning ? (session.Job == 31 ? (string.IsNullOrEmpty(machinist.BurstStatus) ? machinist.Status : $"{machinist.Status} {machinist.BurstStatus}") : session.Job is 23 or 38 ? ranged.Status : XaiverRoleLab.Find(session.Job).Role == "Melee" ? melee.Status : XaiverRoleLab.Find(session.Job).Role == "Caster" ? caster.Status : XaiverRoleLab.Find(session.Job).Role == "Healer" ? healer.Status : tank.Status) : status;

    internal static string? StartBlockedReason() => ReadArmContext(out _);

    private static string? ReadArmContext(out IPlayerCharacter? actor)
    {
        actor = null;
        if (!Plugin.ClientState.IsLoggedIn) return "尚未登入遊戲。";
        if (Plugin.ClientState.IsPvP) return "PvP 不支援自動循環。";
        if (Plugin.ObjectTable.LocalPlayer is not { CurrentHp: > 0 } player)
            return "無法取得存活的玩家角色。";
        var job = player.ClassJob.RowId;
        if (player.GameObjectId == 0 || Plugin.ClientState.TerritoryType == 0)
            return "目前角色或區域資料不完整。";
        if (XaiverRoleLab.Find(job).Capability != XaiverJobCapability.ManualStart)
            return "此職業尚未支援循環。";
        if (!Plugin.RotationEnabledFor(job))
            return "此職業未設定 PvE 預設。";
        actor = player;
        return null;
    }

    public void Start(bool areaMode, bool automatic = false)
    {
        var reason = ReadArmContext(out var player);
        if (reason is not null || player == null)
        {
            Stop(reason ?? "目前角色資料不完整。");
            return;
        }

        var context = (player.ClassJob.RowId, player.GameObjectId, Plugin.ClientState.TerritoryType);
        if (IsEnabled && armed != context) ResetSession("已切換角色、職業或區域。");
        armed = context;
        mode.Select(automatic ? XaiverFloatingMode.Auto : XaiverFloatingMode.Manual);
        if (!IsRunning) area = areaMode;
        nextAutoSelection = 0;
        nextInitialTargetCheck = 0;
        if (!IsRunning) status = "模式已選擇；等待進入戰鬥。";
        // Update is the only path to arm a job executor. A click never casts or initiates combat.
    }

    private bool ActivateSession(XaiverAutoRun candidate, IBattleNpc current)
    {
        Plugin.Trace.Clear();
        Plugin.TrainingHint.Clear();
        if (candidate.Job == 31)
        {
            machinist.Start(area, current);
            if (!machinist.IsRunning)
            {
                status = machinist.Status;
                return false;
            }
        }
        else if (candidate.Job is 23 or 38)
        {
            if (!ranged.Start(candidate.Job))
            {
                status = ranged.Status;
                return false;
            }
        }
        else if (XaiverRoleLab.Find(candidate.Job).Role == "Melee")
        {
            if (!melee.Start(candidate.Job, area))
            {
                status = melee.Status;
                return false;
            }
        }
        else if (XaiverRoleLab.Find(candidate.Job).Role == "Caster")
        {
            if (!caster.Start(candidate.Job, area))
            {
                status = caster.Status;
                return false;
            }
        }
        else if (XaiverRoleLab.Find(candidate.Job).Role == "Healer")
        {
            if (!healer.Start(candidate.Job, area))
            {
                status = healer.Status;
                return false;
            }
        }
        else if (!tank.Start(candidate.Job, area))
        {
            status = tank.Status;
            return false;
        }
        session = candidate;
        activeEnemy = current;
        nextAutoSelection = 0;
        waitingForTarget = false;
        return true;
    }

    public void RequestAstrologianCard()
    {
        if (IsRunning && session.Job == 33)
            healer.RequestAstrologianCard();
    }

    public void Stop(string reason = "關閉")
    {
        mode.Select(XaiverFloatingMode.Off);
        armed = default;
        ResetSession(reason);
    }

    private void ResetSession(string reason)
    {
        session = default;
        Plugin.TrainingHint.Clear();
        activeEnemy = null;
        nextAutoSelection = 0;
        nextInitialTargetCheck = 0;
        waitingForTarget = false;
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
        if (!IsEnabled)
            return;
        var blocked = ReadArmContext(out var actor);
        if (blocked is not null || actor == null ||
            (actor.ClassJob.RowId, actor.GameObjectId, Plugin.ClientState.TerritoryType) != armed)
        {
            Stop(blocked ?? "角色、職業或區域已變更，循環已關閉。");
            return;
        }

        // A preselected mode never initiates combat. On combat end keep the user's selection
        // but discard every previous target, card request, mudra and pending attack.
        var inCombat = Plugin.Condition[ConditionFlag.InCombat];
        if (mode.Observe(inCombat, false) == XaiverRotationPhase.WaitingForCombat)
        {
            if (IsRunning) ResetSession("模式已選擇；等待進入戰鬥。");
            waitingForTarget = false;
            status = "模式已選擇；等待進入戰鬥。";
            return;
        }

        var now = Environment.TickCount64;
        if (!IsRunning)
        {
            if (now < nextInitialTargetCheck) return;
            nextInitialTargetCheck = now + 250;
            var first = XaiverTargetSelector.Select(actor,
                AutomaticTargeting ? Plugin.AutoTargetPriority : XaiverTargetPriority.Manual, 0);
            if (first == null)
            {
                waitingForTarget = true;
                return;
            }

            var next = new XaiverAutoRun(armed.Job, armed.Actor, first.GameObjectId, armed.Territory);
            if (!next.IsValid || !ActivateSession(next, first))
            {
                Stop(next.IsValid ? status : "目前戰鬥目標資料不完整。");
                return;
            }
        }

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
            Plugin.TrainingHint.Clear();
            return;
        }
        waitingForTarget = false;
        if (session.Target != target.GameObjectId) Plugin.TrainingHint.Clear();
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

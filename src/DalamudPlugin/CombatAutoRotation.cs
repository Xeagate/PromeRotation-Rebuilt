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
    private bool supportSession;
    private long nextAutoSelection;
    private IBattleNpc? activeEnemy;
    private readonly XaiverFloatingControlState mode = new();
    private (uint Job, ulong Actor, uint Territory) armed;
    private long nextInitialTargetCheck;
    private long targetReadyAt;
    public XaiverFloatingMode SelectedMode => mode.Selected;
    public bool AutomaticTargeting => SelectedMode == XaiverFloatingMode.Auto;
    public bool IsEnabled => mode.IsEnabled;
    private string status = "關閉";

    public bool IsRunning => session.IsValid || supportSession;
    public bool AreaMode => area;
    internal XaiverMachinistOpener MachinistOpenerStep => machinist.OpenerStep;
    public uint ActiveJob => IsEnabled ? armed.Job : 0;
    public string Status
    {
        get
        {
            if (waitingForTarget)
                return supportSession ? $"沒有可攻擊目標，僅處理隊伍治療。{healer.Status}"
                    : AutomaticTargeting ? "等待已交戰且在範圍內的敵人；也可用手動模式選敵。"
                    : "等待你選擇可攻擊的 PvE 目標。";
            if (!IsRunning) return status;
            if (Plugin.IsTraining) return "練習模式：只提示，不會送出技能。";

            var executorStatus = session.Job == 31
                ? (string.IsNullOrEmpty(machinist.BurstStatus) ? machinist.Status : $"{machinist.Status} {machinist.BurstStatus}")
                : session.Job is 23 or 38 ? ranged.Status
                : XaiverRoleLab.Find(session.Job).Role switch
                {
                    "Melee" => melee.Status,
                    "Caster" => caster.Status,
                    "Healer" => healer.Status,
                    _ => tank.Status
                };
            var lastActivity = Math.Max(targetReadyAt, Plugin.Trace.LatestAcceptedAt);
            if (lastActivity > 0 && Environment.TickCount64 - lastActivity >= 8_000)
                return $"已有目標，但 8 秒未送出技能。請檢查距離、同步等級及技能開關。{executorStatus}";
            return executorStatus;
        }
    }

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

    private bool ActivateSession(XaiverAutoRun candidate, IBattleNpc? current)
    {
        var isHealer = XaiverRoleLab.Find(candidate.Job).Role == "Healer";
        // Target-less sessions exist only for healer triage, and never run an attack executor.
        if (current is null ? !isHealer || candidate.Target != 0 || candidate.Actor == 0 || candidate.Territory == 0
            : !candidate.IsValid || candidate.Target != current.GameObjectId)
        {
            status = "目前戰鬥角色或目標資料不完整。";
            return false;
        }
        Plugin.Trace.Clear();
        Plugin.TrainingHint.Clear();
        if (candidate.Job == 31)
        {
            if (current is not { } mchTarget) return false;
            machinist.Start(area, mchTarget);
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
        supportSession = isHealer;
        activeEnemy = current;
        targetReadyAt = current is not null ? Environment.TickCount64 : 0;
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
        supportSession = false;
        Plugin.TrainingHint.Clear();
        activeEnemy = null;
        targetReadyAt = 0;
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
        var dragonLine = armed.Job == 22 && area;
        if (!IsRunning)
        {
            if (now < nextInitialTargetCheck) return;
            nextInitialTargetCheck = now + 250;
            var first = XaiverTargetSelector.Select(actor,
                AutomaticTargeting ? Plugin.AutoTargetPriority : XaiverTargetPriority.Manual, 0, dragonLine, area);
            if (first == null && XaiverRoleLab.Find(armed.Job).Role != "Healer")
            {
                waitingForTarget = true;
                return;
            }

            var next = new XaiverAutoRun(armed.Job, armed.Actor, first?.GameObjectId ?? 0, armed.Territory);
            if (!ActivateSession(next, first))
            {
                Stop(status);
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
                activeEnemy = XaiverTargetSelector.Select(actor, Plugin.AutoTargetPriority, session.Target, dragonLine, area);
        }

        if (activeEnemy is not { IsTargetable: true, CurrentHp: > 0 } target ||
            (AutomaticTargeting && !XaiverTargetSelector.CanContinueAuto(actor, target)))
        {
            if (!waitingForTarget) Plugin.TrainingHint.Clear();
            waitingForTarget = true;
            if (supportSession) healer.Update(actor, null);
            return;
        }
        if (waitingForTarget || session.Target != target.GameObjectId)
        {
            Plugin.TrainingHint.Clear();
            targetReadyAt = now;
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

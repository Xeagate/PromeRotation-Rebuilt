using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Dalamud.Game;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using XaiverRotation.Engine;
using Lumina.Excel.Sheets;
using GameAction = Lumina.Excel.Sheets.Action;
using GameItem = Lumina.Excel.Sheets.Item;
using ActionType = FFXIVClientStructs.FFXIV.Client.Game.ActionType;

namespace Xaiver.Dalamud;

internal sealed class XaiverTimelineExecutor
{
    private readonly XaiverOpenerSequence sequence = new();
    private XaiverTimelinePlan? plan;
    private XaiverTimelinePlan? authorized;
    private XaiverTimelineContext owner;
    private long lastArmedAt;
    private (bool Automatic, bool Area)? suspendedWipeMode;
    private readonly XaiverWipeOpenerRetry retry = new();
    private ulong pinnedEnemy;
    internal string Status { get; private set; } = "";
    internal bool Active => sequence.IsActive;
    internal bool RetryPending => retry.IsPending;

    internal XaiverOpenerRetryGrant? CaptureWipeRetry(XaiverTimelinePlayback playback, bool enabled, bool automatic, bool area, long now)
    {
        // The timeline may have stopped just before the native wipe event because the local player died.
        var observed = XaiverTimelineObservation.Context(requireAlive: false);
        return (enabled || suspendedWipeMode.HasValue) && !Plugin.IsTraining && authorized is { } candidate &&
            ReferenceEquals(candidate, playback.Plan) && (!observed.IsValid || observed == owner) &&
            (playback.IsArmed || (now >= lastArmedAt && now - lastArmedAt < 30_000))
            ? new(candidate, owner, suspendedWipeMode?.Automatic ?? automatic, suspendedWipeMode?.Area ?? area) : null;
    }

    internal void QueueWipeRetry(XaiverOpenerRetryGrant grant, long now)
    {
        retry.Queue(grant, now);
        Status = "團滅：已清除舊起手，等待復活與退戰後自動預備。";
    }

    internal void ObserveWipeRetry(XaiverTimelinePlayback playback, CombatAutoRotation rotation, long now, bool visible)
    {
        if (!retry.IsPending) return;
        var candidate = retry.Consume(playback.Plan, XaiverTimelineObservation.Context(requireAlive: false), now,
            visible && Plugin.ClientState.IsLoggedIn && !Plugin.ClientState.IsPvP && !Plugin.IsTraining,
            Plugin.ObjectTable.LocalPlayer is { CurrentHp: > 0 } && !Plugin.Condition[ConditionFlag.Unconscious],
            Plugin.Condition[ConditionFlag.InCombat],
            Plugin.Condition[ConditionFlag.BetweenAreas] || Plugin.Condition[ConditionFlag.OccupiedInCutSceneEvent],
            ReadCountdown() != null);
        if (candidate is { } next)
        {
            if (playback.Arm(next.Owner, alreadyInCombat: false))
            {
                rotation.Start(areaMode: next.AreaMode, automatic: next.AutomaticTargeting);
                if (rotation.IsEnabled)
                {
                    Arm(next.Plan);
                    Status = "團滅後已自動預備，等待下一次倒數或進戰。";
                    return;
                }
            }
            playback.Stop("無法重新預備自動起手，請確認職業循環設定。");
        }
        if (!retry.IsPending) Status = "已取消自動重新預備。";
    }

    internal void SuspendWipeAuthorization(bool automatic, bool area)
    {
        Reset();
        if (authorized is not null) suspendedWipeMode = (automatic, area);
    }

    internal void Forget()
    {
        Reset();
        retry.Cancel();
        authorized = null;
        owner = default;
        lastArmedAt = 0;
        suspendedWipeMode = null;
    }

    internal void Arm(XaiverTimelinePlan candidate)
    {
        Reset();
        retry.Cancel();
        plan = authorized = candidate;
        owner = XaiverTimelineObservation.Context();
        lastArmedAt = Environment.TickCount64;
        suspendedWipeMode = null;
        sequence.Arm(candidate.OpenerActions);
        Status = "自動起手已預備，等待遊戲倒數或進戰。";
    }

    internal void Reset()
    {
        sequence.Stop();
        pinnedEnemy = 0;
        plan = null;
        Status = "";
    }

    internal unsafe bool Tick(XaiverTimelinePlayback playback, long now)
    {
        if (authorized is not null && !ReferenceEquals(playback.Plan, authorized)) Forget();
        if (playback.IsArmed && ReferenceEquals(playback.Plan, authorized)) lastArmedAt = now;
        if (plan == null) return false;
        if (!playback.IsArmed || !ReferenceEquals(playback.Plan, plan) || Plugin.IsTraining ||
            Plugin.ObjectTable.LocalPlayer is not { CurrentHp: > 0 } player ||
            Plugin.ClientState.IsPvP || Plugin.Condition[ConditionFlag.Unconscious])
        {
            Reset();
            return false;
        }
        if (!sequence.IsActive) return false;
        var fighting = playback.InProgress;
        var target = Plugin.TargetManager.Target as IBattleNpc;
        if (pinnedEnemy != 0 && target?.GameObjectId != pinnedEnemy)
        {
            sequence.Stop();
            Status = "起手已停止：原目標已變更，不補放技能。";
            return false;
        }

        long? countdown = fighting ? null : ReadCountdown();
        var next = sequence.Next(now, fighting, playback.Elapsed, countdown);
        if (next is { } action)
        {
            if (Submit(player, target, action, fighting, countdown))
            {
                if (!action.Self && target is not null) pinnedEnemy = target.GameObjectId;
                sequence.Accepted();
                Status = $"自動起手已送出：{action.Label}。";
                return true;  // Never submit from the regular rotation in the same frame.
            }
            Status = $"自動起手等待：{action.Label}（動作、冷卻或目標未就緒）。";
        }
        if (sequence.PendingStep is { } pending && (fighting || countdown.HasValue))
        {
            var intended = pending.Self || pending.Kind == XaiverOpenerActionKind.Item
                ? player.GameObjectId : target?.GameObjectId ?? 0;
            Plugin.NextAction.Observe(pending.Row, pending.Label, intended, now, XaiverNextActionStage.Scheduled);
        }
        if (!sequence.IsActive)
            Status = "自動起手已結束或取消；不會補放過期動作。";
        return sequence.IsActive && fighting;
    }

    private static unsafe long? ReadCountdown()
    {
        var agent = AgentCountDownSettingDialog.Instance();
        if (agent == null || !agent->Active || !float.IsFinite(agent->TimeRemaining) ||
            agent->TimeRemaining is <= 0 or > 120)
            return null;
        return (long)(agent->TimeRemaining * 1000);
    }

    private unsafe bool Submit(IPlayerCharacter player, IBattleNpc? enemy, XaiverOpenerAction step,
        bool fighting, long? countdown)
    {
        var manager = ActionManager.Instance();
        if (manager == null || manager->ActionQueued || player.IsCasting ||
            !float.IsFinite(manager->AnimationLock) || manager->AnimationLock != 0 ||
            Plugin.Condition[ConditionFlag.BetweenAreas] || Plugin.Condition[ConditionFlag.OccupiedInCutSceneEvent])
            return false;

        if (step.Kind == XaiverOpenerActionKind.Item)
        {
            if (fighting || countdown is null) return false;
            if (ValidateItem(step) != XaiverOpenerIssue.None || !HasItem(step)) return false;
            var itemAction = step.Row + (step.HighQuality ? 1_000_000u : 0u);
            return SubmitNative(manager, ActionType.Item, itemAction, step, 0xE0000000, 65535);
        }

        var job = player.ClassJob.RowId;
        if (ValidateAction(step, job) != XaiverOpenerIssue.None || !AllowsActionForm(step.Row, job))
            return false;
        var parent = XaiverOpenerValidation.RequiredActionParent(job, step.Row);
        if (parent != 0 && !XaiverOpenerValidation.MatchesObservedForm(step.Row, parent,
                manager->GetAdjustedActionId(parent), HasOwnStatus(player, 3865), HasOwnStatus(player, 3866),
                HasOwnStatus(player, 851)))
            return false;

        var targetId = step.Self ? player.GameObjectId : enemy?.GameObjectId ?? 0;
        if (targetId == 0 || (!step.Self && (enemy is null || !enemy.IsTargetable || enemy.CurrentHp == 0 ||
                (fighting ? !XaiverPveTarget.IsAttackable(enemy) :
                    (enemy.StatusFlags & (StatusFlags.Hostile | StatusFlags.Friend | StatusFlags.PartyMember | StatusFlags.AllianceMember)) != StatusFlags.Hostile))))
            return false;

        if (!fighting)
        {
            if (countdown is not { } left) return false;
            var castMs = ActionManager.GetAdjustedCastTime(ActionType.Action, step.Row);
            if (!step.Self && (step.Kind != XaiverOpenerActionKind.Gcd || castMs <= 0 || castMs < left || castMs > left + 500))
                return false;
            if (step.Self && step.Kind != XaiverOpenerActionKind.Ability) return false;
        }
        else if (step.Kind == XaiverOpenerActionKind.Ability)
        {
            var gcd = manager->GetRecastGroupDetail(57); // Native global recast group, zero-based.
            if (gcd == null || !gcd->IsActive) return false;
            var remaining = gcd->Total - gcd->Elapsed;
            if (player.ClassJob.RowId == 31 && step.Row is 36979 or 36980 && XaiverWeaveBudget.IsShortCycle(gcd->Total)
                ? !XaiverMachinistLivePolicy.CanWeaveOverheatDamage(sequence.ConfirmedWeaves, remaining, 0)
                : !XaiverWeaveBudget.CanWeave(sequence.ConfirmedWeaves, remaining, XaiverWeaveBudget.IsShortCycle(gcd->Total)))
                return false;
        }

        return SubmitNative(manager, ActionType.Action, step.Row, step, targetId);
    }

    private unsafe bool SubmitNative(ActionManager* manager, ActionType type, uint id,
        XaiverOpenerAction step, ulong target, uint extra = 0)
    {
        if (manager->GetActionStatus(type, id, target) != 0 ||
            Plugin.TrainingBlocksSubmission(step.Row, step.Label, target))
            return false;
        if (!manager->UseAction(type, id, target, extra))
        {
            sequence.BackoffNativeReject(Environment.TickCount64);
            return false;
        }
        Plugin.Trace.Accepted(step.Row, step.Label, Environment.TickCount64);
        return true;
    }

    internal readonly record struct PreflightFinding(XaiverOpenerAction Step, XaiverOpenerIssue Issue)
    {
        internal string Describe()
        {
            var position = Step.At < 0 ? $"倒數剩 {-Step.At / 1000d:0.###} 秒" : $"第 {Step.Slot} 個 GCD";
            var field = Step.Kind == XaiverOpenerActionKind.Item ? "itemId" : "actionId";
            var how = Issue switch
            {
                XaiverOpenerIssue.UnknownSkill => "查無此技能，請核對技能 ID。",
                XaiverOpenerIssue.PvpSkill => "這是 PvP 技能，不能用於 PvE 自動起手。",
                XaiverOpenerIssue.WrongJob => "不是此職業可使用的技能形態。",
                XaiverOpenerIssue.WrongKind => Step.Kind == XaiverOpenerActionKind.Gcd
                    ? "不是武器技或法術，請確認是否應放在插技欄。" : "不是 oGCD 能力，請確認是否應放在主技能欄。",
                XaiverOpenerIssue.GroundTarget => "地面指定技能不支援自動起手。",
                XaiverOpenerIssue.WrongTarget => Step.Self ? "此技能不能套用到自身，請核對 self。"
                    : "此技能不能對敵使用；自身技能請設 self: true。",
                XaiverOpenerIssue.UnknownItem => "查無此物品，請填未加 HQ 偏移的原始道具 ID。",
                XaiverOpenerIssue.NotBurstMedicine => "不是支援的爆發藥。",
                XaiverOpenerIssue.SkillDisabled => "這個技能已停用，起手會跳過。",
                XaiverOpenerIssue.ItemMissing => "背包中沒有指定品質的爆發藥，起手會跳過。",
                _ => ""
            };
            return $"{position}｜{Step.Label}（{field} {Step.Row}）：{how}";
        }
    }

    internal static List<PreflightFinding> Preflight(XaiverTimelinePlan plan)
    {
        var findings = new List<PreflightFinding>();
        var local = Plugin.ObjectTable.LocalPlayer;
        var hasMatchingActor = Plugin.ClientState.IsLoggedIn && local?.ClassJob.RowId == plan.Job;
        foreach (var step in plan.OpenerActions)
        {
            var issue = step.Kind == XaiverOpenerActionKind.Item ? ValidateItem(step) : ValidateAction(step, plan.Job);
            if (issue == XaiverOpenerIssue.None && hasMatchingActor)
            {
                if (step.Kind == XaiverOpenerActionKind.Item && !HasItem(step)) issue = XaiverOpenerIssue.ItemMissing;
                if (step.Kind != XaiverOpenerActionKind.Item && !AllowsActionForm(step.Row, plan.Job)) issue = XaiverOpenerIssue.SkillDisabled;
            }
            if (issue != XaiverOpenerIssue.None) findings.Add(new(step, issue));
        }
        return findings;
    }

    private static unsafe bool HasItem(XaiverOpenerAction step)
    {
        var inventory = InventoryManager.Instance();
        return inventory != null && inventory->GetInventoryItemCount(step.Row, step.HighQuality) > 0;
    }

    private static XaiverOpenerIssue ValidateItem(XaiverOpenerAction step)
    {
        // Fixed language classification; never inspect localized client UI or the user-written label.
        if (!Plugin.DataManager.GetExcelSheet<GameItem>(ClientLanguage.English).TryGetRow(step.Row, out var item))
            return XaiverOpenerValidation.CheckItem(false, false);
        return XaiverOpenerValidation.CheckItem(true,
            Regex.IsMatch(item.Name.ToString(), @"^Grade [0-9]{1,2} (?:Gemdraught|Tincture) of (?:Strength|Dexterity|Intelligence|Mind|Vitality)$",
                RegexOptions.CultureInvariant));
    }

    private static XaiverOpenerIssue ValidateAction(XaiverOpenerAction step, uint job)
    {
        if (!Plugin.DataManager.GetExcelSheet<GameAction>().TryGetRow(step.Row, out var row))
            return XaiverOpenerValidation.CheckAction(step, default);
        return XaiverOpenerValidation.CheckAction(step, new(true, row.IsPvP,
            BelongsTo(row, job), row.ActionCategory.RowId, row.TargetArea, row.CanTargetSelf, row.CanTargetHostile));
    }

    private static bool AllowsActionForm(uint row, uint job)
    {
        var parent = XaiverOpenerValidation.RequiredActionParent(job, row);
        return parent == 0 ? Plugin.AllowsSkill(row) : Plugin.AllowsSkill(parent, row);
    }

    private static bool HasOwnStatus(IPlayerCharacter player, uint id)
    {
        foreach (var status in player.StatusList)
            if (status.StatusId == id && status.SourceId == player.EntityId &&
                float.IsFinite(status.RemainingTime) && status.RemainingTime > 0)
                return true;
        return false;
    }

    private static bool BelongsTo(GameAction action, uint job)
    {
        uint baseClass = job switch
        {
            19 => 1, 20 => 2, 21 => 3, 22 => 4, 23 => 5, 24 => 6, 25 => 7, 27 or 28 => 26, 30 => 29, _ => job
        };
        var roleField = action.IsRoleAction && action.ClassJobCategory.IsValid ?
            typeof(ClassJobCategory).GetProperty(XaiverRoleLab.Find(job).Code) : null;
        return (action.IsPlayerAction && (action.ClassJob.RowId == job || action.ClassJob.RowId == baseClass)) ||
            roleField?.GetValue(action.ClassJobCategory.Value) is true ||
            (job == 31 && action.ClassJobCategory.RowId == 96 &&
             action.RowId is 2876 or 7414 or 36978 or 36979 or 36980 or 36981 or 36982);
    }
}

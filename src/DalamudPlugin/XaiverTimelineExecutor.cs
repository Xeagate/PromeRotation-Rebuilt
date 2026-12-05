using System;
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
    private bool? suspendedWipeMode;
    private readonly XaiverWipeOpenerRetry retry = new();
    private ulong pinnedEnemy;
    internal string Status { get; private set; } = "";
    internal bool Active => sequence.IsActive;
    internal bool RetryPending => retry.IsPending;

    internal XaiverOpenerRetryGrant? CaptureWipeRetry(XaiverTimelinePlayback playback, bool enabled, bool automatic, long now)
    {
        // The timeline may have stopped just before the native wipe event because the local player died.
        var observed = XaiverTimelineObservation.Context(requireAlive: false);
        return (enabled || suspendedWipeMode.HasValue) && !Plugin.IsTraining && authorized is { } candidate &&
            ReferenceEquals(candidate, playback.Plan) && (!observed.IsValid || observed == owner) &&
            (playback.IsArmed || (now >= lastArmedAt && now - lastArmedAt < 30_000))
            ? new(candidate, owner, suspendedWipeMode ?? automatic) : null;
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
                rotation.Start(areaMode: false, automatic: next.AutomaticTargeting);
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

    internal void SuspendWipeAuthorization(bool automatic)
    {
        Reset();
        if (authorized is not null) suspendedWipeMode = automatic;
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

    private static unsafe bool Submit(IPlayerCharacter player, IBattleNpc? enemy, XaiverOpenerAction step,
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
            // Do not treat arbitrary inventory objects as consumable burst medicine. Read a fixed-language
            // sheet for classification, not the client UI language; selection and dispatch always use the row ID.
            if (!Plugin.DataManager.GetExcelSheet<GameItem>(ClientLanguage.English).TryGetRow(step.Row, out var item) ||
                !Regex.IsMatch(item.Name.ToString(), @"^Grade [0-9]{1,2} (?:Gemdraught|Tincture) of (?:Strength|Dexterity|Intelligence|Mind|Vitality)$",
                    RegexOptions.CultureInvariant))
                return false;
            var inventory = InventoryManager.Instance();
            if (inventory == null || inventory->GetInventoryItemCount(step.Row, step.HighQuality) <= 0) return false;
            var itemAction = step.Row + (step.HighQuality ? 1_000_000u : 0u);
            return SubmitNative(manager, ActionType.Item, itemAction, step, 0xE0000000, 65535);
        }

        var sheet = Plugin.DataManager.GetExcelSheet<GameAction>();
        if (!sheet.TryGetRow(step.Row, out var row) || row.IsPvP ||
            !BelongsTo(row, player.ClassJob.RowId) || row.TargetArea || !Plugin.AllowsSkill(step.Row))
            return false;
        // Do not silently substitute a different move for a conditional action. The actual native
        // action is checked every frame; caller supplies the concrete row to be used in this slot.
        var category = row.ActionCategory.RowId;
        if (step.Kind == XaiverOpenerActionKind.Gcd ? category is not (2 or 3) : category != 4)
            return false;
        if (step.Self ? !row.CanTargetSelf : !row.CanTargetHostile) return false;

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
                ? !XaiverMachinistLivePolicy.CanWeaveOverheatDamage(0, remaining, 0)
                : !XaiverWeaveBudget.CanWeave(0, remaining, XaiverWeaveBudget.IsShortCycle(gcd->Total)))
                return false;
        }

        return SubmitNative(manager, ActionType.Action, step.Row, step, targetId);
    }

    private static unsafe bool SubmitNative(ActionManager* manager, ActionType type, uint id,
        XaiverOpenerAction step, ulong target, uint extra = 0)
    {
        if (Plugin.TrainingBlocksSubmission(step.Row, step.Label) ||
            manager->GetActionStatus(type, id, target) != 0 || !manager->UseAction(type, id, target, extra))
            return false;
        Plugin.Trace.Accepted(step.Row, step.Label, Environment.TickCount64);
        return true;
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

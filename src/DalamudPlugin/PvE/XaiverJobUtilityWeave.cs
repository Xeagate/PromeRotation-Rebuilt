using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using XaiverRotation.Engine;
using GameAction = Lumina.Excel.Sheets.Action;

namespace Xaiver.Dalamud;

/// <summary>Only selects a candidate. The active adapter owns its native submission and weave accounting.</summary>
internal static class XaiverJobUtilityWeave
{
    internal readonly record struct Candidate(uint Row, string Name, ulong Target);
    private const ulong Self = 0xE000_0000;

    internal static unsafe Candidate? Find(ActionManager* manager, IPlayerCharacter actor, IBattleNpc enemy)
    {
        if (actor.IsCasting || Plugin.ClientState.IsPvP) return null;
        var job = actor.ClassJob.RowId;
        var options = Plugin.CombatOptionsFor(job);
        if ((options & XaiverJobCombatOption.AllowInterrupt) != 0 && enemy.GameObjectId != 0 &&
            enemy.CastActionId != 0 && XaiverJobCombatOptions.CanInterrupt(enemy.IsCasting, enemy.IsCastInterruptible) &&
            XaiverPveTarget.IsAttackable(enemy) &&
            Ready(manager, XaiverJobCombatOptions.InterruptFor(job), actor.Level, enemy.GameObjectId) is { } interrupt)
            return interrupt;

        if ((options & XaiverJobCombatOption.AllowSelfProtection) != 0 &&
            XaiverJobCombatOptions.NeedsSelfProtection(actor.CurrentHp, actor.MaxHp))
            return Ready(manager, XaiverJobCombatOptions.ProtectionFor(job), actor.Level, Self);

        return null;
    }

    private static unsafe Candidate? Ready(ActionManager* manager, XaiverJobUtilityAction action, uint level, ulong target)
    {
        if (action.Row == 0 || level < action.MinimumLevel || !Plugin.AllowsSkill(action.Row) ||
            !Plugin.DataManager.GetExcelSheet<GameAction>().TryGetRow(action.Row, out var row) ||
            !row.IsRoleAction || row.IsPvP || manager->GetAdjustedActionId(action.Row) != action.Row ||
            XaiverLiveDiagnostics.Readiness(manager->GetActionStatus(ActionType.Action, action.Row, target), action.Row) != 0)
            return null;

        return new Candidate(action.Row, action.Key, target);
    }
}

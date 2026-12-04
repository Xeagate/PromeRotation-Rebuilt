using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using PromeRotation.Rebuilt.Engine;

namespace Xaiver.Dalamud;

/// <summary>Read-only target selection; never changes the game's selected target.</summary>
internal static class XaiverTargetSelector
{
    internal static IBattleNpc? Select(IPlayerCharacter actor, XaiverTargetPriority priority, ulong previousTarget)
    {
        if (priority == XaiverTargetPriority.Manual)
            return Plugin.TargetManager.Target is IBattleNpc current &&
                   (previousTarget == 0 || current.GameObjectId == previousTarget || IsFighting(current)) &&
                   XaiverPveTarget.IsAttackable(current) ? current : null;
        if (!Enum.IsDefined(priority))
            return null;

        var engagedTargets = new HashSet<ulong> { actor.GameObjectId };
        for (var i = 0; i < Plugin.PartyList.Length; i++)
            if (Plugin.PartyList[i]?.GameObject is IPlayerCharacter { CurrentHp: > 0, GameObjectId: not 0 } member)
                engagedTargets.Add(member.GameObjectId);

        IBattleNpc? best = null;
        XaiverTargetSample bestSample = default;
        foreach (var obj in Plugin.ObjectTable)
        {
            if (obj is not IBattleNpc { IsTargetable: true, CurrentHp: > 0 } enemy ||
                !IsFighting(enemy) || !engagedTargets.Contains(enemy.TargetObjectId))
                continue;
            var distance = Vector3.Distance(actor.Position, enemy.Position);
            if (!float.IsFinite(distance) || !float.IsFinite(enemy.HitboxRadius))
                continue;
            var toHitbox = Math.Max(0, distance - Math.Max(0, enemy.HitboxRadius));
            var sample = new XaiverTargetSample(enemy.GameObjectId, enemy.CurrentHp, enemy.MaxHp);
            if (toHitbox > EffectiveRange(actor) || !XaiverTargetRanking.AllowsAutoCandidate(true, true, toHitbox) ||
                !XaiverTargetRanking.Prefers(priority, sample, bestSample, previousTarget) ||
                !XaiverPveTarget.IsAttackable(enemy))
                continue;
            best = enemy;
            bestSample = sample;
        }
        return best;
    }

    internal static bool CanContinueAuto(IPlayerCharacter actor, IBattleNpc enemy)
    {
        if (!IsFighting(enemy) || !XaiverPveTarget.IsAttackable(enemy)) return false;
        var separation = Vector3.Distance(actor.Position, enemy.Position);
        if (!float.IsFinite(separation) || !float.IsFinite(enemy.HitboxRadius) ||
            Math.Max(0, separation - Math.Max(0, enemy.HitboxRadius)) > EffectiveRange(actor))
            return false;
        var attacked = enemy.TargetObjectId;
        if (attacked == 0) return false;
        if (attacked == actor.GameObjectId) return true;
        for (var i = 0; i < Math.Min(Plugin.PartyList.Length, 8); i++)
            if (Plugin.PartyList[i]?.GameObject is IPlayerCharacter { CurrentHp: > 0 } ally &&
                ally.GameObjectId == attacked)
                return true;
        return false;
    }

    private static float EffectiveRange(IPlayerCharacter actor) =>
        XaiverRoleLab.Find(actor.ClassJob.RowId).Role is "Melee" or "Tank" ? 5 : 25;

    private static bool IsFighting(IBattleNpc npc) => (npc.StatusFlags & StatusFlags.InCombat) != 0;
}

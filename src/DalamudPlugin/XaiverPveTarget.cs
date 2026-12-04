using System;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using PromeRotation.Rebuilt.Engine;
using NativeCharacter = FFXIVClientStructs.FFXIV.Client.Game.Character.Character;

namespace Xaiver.Dalamud;

internal static class XaiverPveTarget
{
    private static bool classificationUnavailable;

    internal static bool TryObserve(out XaiverAutoRun run, out IPlayerCharacter? actor, out IBattleNpc? target)
    {
        run = default;
        actor = null;
        target = null;
        var loggedIn = Plugin.ClientState.IsLoggedIn;
        var pvp = Plugin.ClientState.IsPvP;
        var inCombat = Plugin.Condition[ConditionFlag.InCombat];
        if (!loggedIn || pvp || !inCombat ||
            Plugin.ObjectTable.LocalPlayer is not { CurrentHp: > 0 } player ||
            Plugin.TargetManager.Target is not IBattleNpc { IsTargetable: true, CurrentHp: > 0 } enemy)
            return false;

        var flagged = (enemy.StatusFlags & StatusFlags.Hostile) != 0;
        var classified = !flagged && IsNativeEnemy(enemy);
        if (!XaiverPveTargetPolicy.Allows(loggedIn, pvp, inCombat, true, true, flagged, classified))
            return false;

        run = new(player.ClassJob.RowId, player.GameObjectId, enemy.GameObjectId, Plugin.ClientState.TerritoryType);
        if (!run.IsValid) return false;
        actor = player;
        target = enemy;
        return true;
    }

    private static unsafe bool IsNativeEnemy(IBattleNpc target)
    {
        if (classificationUnavailable || target.Address == nint.Zero)
            return false;
        try
        {
            return ActionManager.ClassifyTarget((NativeCharacter*)target.Address) == ActionManager.TargetCategory.Enemy;
        }
        catch (Exception ex)
        {
            // Keep the existing positive hostile-flag path when the optional client classifier is unavailable.
            classificationUnavailable = true;
            Plugin.Log.Warning(ex, "Xaiver PvE target classifier unavailable; refusing unknown targets.");
            return false;
        }
    }
}

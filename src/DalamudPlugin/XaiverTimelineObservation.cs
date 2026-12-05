using System;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using XaiverRotation.Engine;

namespace Xaiver.Dalamud;

internal static class XaiverTimelineObservation
{
    private static ulong lastCaster;
    private static uint lastAction;
    private static float lastCastTime;
    private static long nextPoll;

    internal static XaiverTimelineContext Context(bool requireAlive = true)
    {
        if (!Plugin.ClientState.IsLoggedIn || Plugin.ClientState.IsPvP ||
            Plugin.ObjectTable.LocalPlayer is not { } actor || (requireAlive && actor.CurrentHp == 0))
            return default;
        return new(actor.GameObjectId, actor.ClassJob.RowId, Plugin.ClientState.TerritoryType);
    }

    internal static void Update(XaiverTimelinePlayback playback, long now)
    {
        if (!playback.IsArmed)
        {
            lastCaster = 0; lastAction = 0; nextPoll = 0; return;
        }
        playback.Observe(Context(), Plugin.Condition[ConditionFlag.InCombat], now);
        if (!playback.InProgress || now < nextPoll) return;
        nextPoll = now + 80;
        // Only the currently selected hostile is a supported source. This is read-only
        // and does not watch or infer casts from nearby unrelated mobs or packet hooks.
        if (Plugin.TargetManager.Target is IBattleNpc target && target.IsCasting &&
            playback.Plan?.WatchedActions.Contains(target.CastActionId) == true &&
            XaiverPveTarget.IsAttackable(target))
        {
            var castTime = target.CurrentCastTime;
            if (float.IsFinite(castTime) && castTime >= 0 &&
                (target.GameObjectId != lastCaster || target.CastActionId != lastAction || castTime + .15f < lastCastTime))
                playback.RecordCast(target.CastActionId, now - (long)(Math.Min(castTime, 60f) * 1000), target.GameObjectId);
            lastCaster = target.GameObjectId;
            lastAction = target.CastActionId;
            lastCastTime = castTime;
        }
        else { lastCaster = 0; lastAction = 0; }
        playback.Process();
    }
}

namespace PromeRotation.Rebuilt.Engine;

/// <summary>Require a live, selected PvE battle NPC and positive enemy evidence.</summary>
public static class XaiverPveTargetPolicy
{
    public static bool Allows(bool loggedIn, bool inPvp, bool inCombat, bool playerAlive,
        bool liveTargetableBattleNpc, bool hostileFlag, bool classifiedEnemy) =>
        loggedIn && !inPvp && inCombat && playerAlive && liveTargetableBattleNpc &&
        (hostileFlag || classifiedEnemy);
}

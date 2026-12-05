namespace XaiverRotation.Engine;

/// <summary>Selection only. The game still owns timing, targeting, and the single queue slot.</summary>
public static class XaiverManualMacroQueuePolicy
{
    public static bool Allows(bool enabled, bool playablePve, bool macroOrigin,
        bool playerSkill, uint actionId, bool alreadyQueued) =>
        enabled && playablePve && macroOrigin && playerSkill && actionId != 0 && !alreadyQueued;
}

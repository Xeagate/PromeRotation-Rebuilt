namespace PromeRotation.Rebuilt.Engine;

/// <summary>Identity pinned at explicit activation. Nothing re-arms a stopped rotation.</summary>
public readonly record struct XaiverAutoRun(uint Job, ulong Actor, ulong Target, uint Territory)
{
    public bool IsValid => Job != 0 && Actor != 0 && Target != 0 && Actor != Target && Territory != 0;

    public bool CanContinue(XaiverAutoRun observed, bool inCombat, bool inPvP, bool controlVisible) =>
        IsValid && observed == this && inCombat && !inPvP && controlVisible;
}

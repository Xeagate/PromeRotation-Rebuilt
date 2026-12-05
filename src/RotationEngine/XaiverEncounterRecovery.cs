namespace XaiverRotation.Engine;

public enum XaiverRecoveryDecision { Continue, Suspend, Wait, ResumeCurrentFight, RequireRearm }

/// <summary>Tracks death/raise without treating a fresh local combat flag as proof of the same encounter.</summary>
public sealed class XaiverEncounterRecovery
{
    public const long MissingEvidenceTimeoutMilliseconds = 10_000;

    private bool lastAliveInCombat;
    private bool localCombatContinuous;
    private bool allyWitnessedWhileDead;
    private bool requireRearm;
    private long lastEvidence;
    private long? lastObservation;

    public bool IsSuspended { get; private set; }

    public void Reset()
    {
        lastAliveInCombat = false;
        localCombatContinuous = false;
        allyWitnessedWhileDead = false;
        requireRearm = false;
        lastEvidence = 0;
        lastObservation = null;
        IsSuspended = false;
    }

    /// <param name="allyFighting">Positive evidence of a living ally still in this encounter, not an arbitrary new pull.</param>
    public XaiverRecoveryDecision Observe(bool alive, bool inCombat, bool allyFighting, bool confirmedWipe, long now)
    {
        if (requireRearm || confirmedWipe || now < 0 || lastObservation is long prior && now < prior)
            return Rearm();
        lastObservation = now;

        if (!IsSuspended)
        {
            if (alive)
            {
                lastAliveInCombat = inCombat;
                return XaiverRecoveryDecision.Continue;
            }

            if (!lastAliveInCombat) return Rearm();
            IsSuspended = true;
            localCombatContinuous = inCombat;
            allyWitnessedWhileDead = allyFighting;
            lastEvidence = now;
            return XaiverRecoveryDecision.Suspend;
        }

        localCombatContinuous &= inCombat;
        if (!alive && allyFighting) allyWitnessedWhileDead = true;
        var sameFight = localCombatContinuous || (allyWitnessedWhileDead && allyFighting);
        // A late positive observation cannot revive an already expired encounter.
        if (now - lastEvidence >= MissingEvidenceTimeoutMilliseconds)
            return Rearm();
        if (sameFight) lastEvidence = now;

        if (!alive || !inCombat || !sameFight)
            return XaiverRecoveryDecision.Wait;

        IsSuspended = false;
        lastAliveInCombat = true;
        return XaiverRecoveryDecision.ResumeCurrentFight;
    }

    private XaiverRecoveryDecision Rearm()
    {
        IsSuspended = false;
        requireRearm = true;
        return XaiverRecoveryDecision.RequireRearm;
    }
}

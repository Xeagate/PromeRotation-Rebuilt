using XaiverRotation.Engine;
using D = XaiverRotation.Engine.XaiverRecoveryDecision;

namespace XaiverRotation.SmokeTests;

internal static class XaiverEncounterRecoveryTests
{
    public static void Run()
    {
        var recovery = new XaiverEncounterRecovery();
        Expect(D.Continue, true, true, false, false, 0);
        Expect(D.Suspend, false, true, false, false, 1);
        Expect(D.Wait, false, true, false, false, 5_000);
        Expect(D.Wait, false, true, false, false, 9_000);
        Expect(D.ResumeCurrentFight, true, true, false, false, 14_000);
        Expect(D.Continue, true, true, false, false, 14_010);

        recovery.Reset();
        Expect(D.Continue, true, true, false, false, 20_000);
        Expect(D.Suspend, false, false, true, false, 20_100);
        Expect(D.Wait, false, false, true, false, 22_000);
        Expect(D.Wait, true, false, true, false, 22_100);
        Expect(D.ResumeCurrentFight, true, true, true, false, 22_200);

        recovery.Reset();
        Expect(D.Continue, true, true, false, false, 30_000);
        Expect(D.Suspend, false, true, false, false, 30_100);
        Expect(D.Wait, false, false, false, false, 32_000);
        // A pull after raise, even alongside a newly active ally, is not pre-raise evidence.
        Expect(D.Wait, true, true, true, false, 32_200);
        Expect(D.Wait, true, true, true, false, 40_099);
        Expect(D.RequireRearm, true, true, true, false, 40_100);
        Expect(D.RequireRearm, true, true, true, false, 40_200);

        recovery.Reset();
        Expect(D.Continue, true, true, false, false, 50_000);
        Expect(D.Suspend, false, false, false, false, 50_100);
        // Evidence arriving after the grace period is not accepted.
        Expect(D.RequireRearm, false, true, true, false, 60_100);

        recovery.Reset();
        Expect(D.Continue, true, true, false, false, 70_000);
        Expect(D.Suspend, false, true, true, false, 70_100);
        Expect(D.RequireRearm, true, true, true, true, 70_200);
        Expect(D.RequireRearm, true, true, true, false, 70_300);

        recovery.Reset();
        Expect(D.Continue, true, false, false, false, 80_000);
        Expect(D.RequireRearm, false, false, false, false, 80_100);

        recovery.Reset();
        Expect(D.Continue, true, true, false, false, 90_000);
        Expect(D.RequireRearm, false, true, true, false, 89_999);

        void Expect(D expected, bool alive, bool inCombat, bool allyFighting, bool confirmedWipe, long now)
        {
            var actual = recovery.Observe(alive, inCombat, allyFighting, confirmedWipe, now);
            if (actual != expected || recovery.IsSuspended != (expected is D.Suspend or D.Wait))
                throw new Exception($"Recovery at {now}: expected {expected}, received {actual}.");
        }
    }
}

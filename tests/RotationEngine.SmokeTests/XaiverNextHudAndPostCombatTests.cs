using XaiverRotation.Engine;

namespace XaiverRotation.SmokeTests;

internal static class XaiverNextHudAndPostCombatTests
{
    internal static void Run()
    {
        var hint = new XaiverNextActionHint();
        hint.BeginFrame();
        hint.Observe(16498, "Drill", 11, 100, XaiverNextActionStage.Scheduled);
        hint.Observe(25868, "Dosis", 22, 100, XaiverNextActionStage.Ready);
        hint.Observe(2341, "Fallback", 33, 100, XaiverNextActionStage.Ready);
        if (hint.Read(100) is not { Row: 25868, Target: 22, Stage: XaiverNextActionStage.Ready })
            throw new Exception("Next HUD must show the same action/target from the admissible decision.");
        hint.Accepted();
        if (hint.Read(101) != null)
            throw new Exception("An accepted submission cannot also remain the next action.");
        hint.BeginFrame();
        hint.Observe(16498, "Drill", 11, 200, XaiverNextActionStage.Scheduled);
        if (hint.Read(200) is not { Target: 11, Stage: XaiverNextActionStage.Scheduled } ||
            hint.Read(1051) != null || hint.Read(199) != null)
            throw new Exception("Scheduled candidate, expiry or clock rollback is wrong.");
        hint.Clear();
        if (hint.Read(200) != null) throw new Exception("Session change leaked its previous target.");

        var delay = new XaiverPostCombatStop();
        if (delay.Observe(true, false, 1, 8) || delay.Observe(true, false, 50_000, 8) || delay.RemainingSeconds != null)
            throw new Exception("Pre-armed mode timed out before its first fight.");
        delay.Observe(true, true, 51_000, 8);
        if (delay.Observe(true, false, 52_000, 8) || delay.RemainingSeconds != 8 ||
            delay.Observe(true, false, 59_999, 8) || delay.RemainingSeconds != 1)
            throw new Exception("Post-combat wait elapsed too soon.");
        if (delay.Observe(true, true, 60_000, 8) || delay.RemainingSeconds != null)
            throw new Exception("Re-entering combat must cancel the countdown, including at the deadline.");
        if (delay.Observe(true, false, 61_000, 8) || !delay.Observe(true, false, 69_000, 8))
            throw new Exception("A second combat exit needs its own deadline.");
        if (delay.Observe(false, false, 69_001, 8) || delay.Observe(true, false, 89_000, 8))
            throw new Exception("Disabling and re-enabling resurrected an old timer.");
        delay.Observe(true, true, 90_000, 8);
        delay.Observe(true, false, 90_001, 8);
        if (delay.Observe(true, false, 100, 8) || delay.RemainingSeconds != null)
            throw new Exception("Clock regression retained the previous combat timer.");
        delay.Observe(true, true, 120, 1);
        delay.Observe(true, false, 200, 1);
        delay.Reset();
        if (delay.Observe(true, false, 5_000, 1))
            throw new Exception("New session inherited an exit timer.");
        Console.WriteLine("PASS: next-action target and no stale accepted action; combat edge timing, cancellation and reset.");
    }
}

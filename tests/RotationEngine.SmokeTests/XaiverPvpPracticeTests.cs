using XaiverRotation.Engine;
using Kind = XaiverRotation.Engine.XaiverPvpPracticeKind;
using Scenario = XaiverRotation.Engine.XaiverPvpExercise;

namespace XaiverRotation.SmokeTests;

internal static class XaiverPvpPracticeTests
{
    internal static void Run()
    {
        var fingerprints = new HashSet<string>();
        foreach (var job in XaiverPvpCatalog.Jobs)
        {
            var burst = new XaiverPvpPractice(job.JobRow, Scenario.Burst);
            var options = burst.Options();
            if (options.Count != (job.JobRow is 31 or 35 ? 7 : job.JobRow is 25 or 37 or 41 ? 6 : 5) || options.Select(x => x.Move.Name).Distinct().Count() != options.Count ||
                !fingerprints.Add(string.Join("|", options.Select(x => x.Move.Name))))
                throw new Exception($"Incomplete or shared PvP practice set: {job.Code}");
            if (burst.Play(Kind.FollowUp) is not null || burst.Time != 0)
                throw new Exception($"Ungated follow-up: {job.Code}");
            if (burst.Suggest()?.Move.Kind != Kind.Setup ||
                burst.StepDemo()?.Action != options[0].Move.Name)
                throw new Exception($"Broken PvP demo setup: {job.Code}");
            var followDelay = job.JobRow is 33 or 38 ? 2 : 1;
            if (options[0].Move.Timing == XaiverPvpPractice.Slot.Gcd &&
                options[1].Move.Timing == XaiverPvpPractice.Slot.Gcd)
                followDelay = Math.Max(followDelay, XaiverPvpPractice.GcdBeats);
            while (burst.Time < followDelay)
            {
                if (burst.Options().Single(o => o.Move.Kind == Kind.FollowUp).Available ||
                    burst.Play(Kind.FollowUp) is not null)
                    throw new Exception($"PvP transformation is available too soon: {job.Code}");
                burst.StepDemo();
            }
            if (burst.Suggest()?.Move.Kind != Kind.FollowUp ||
                burst.StepDemo()?.Action != options[1].Move.Name)
                throw new Exception($"Broken PvP demo follow-up: {job.Code}");
            if (burst.SetupActive || burst.Play(Kind.Setup) is not null)
                throw new Exception($"Follow-up did not consume window or cooldown is ignored: {job.Code}");

            foreach (var scenario in Enum.GetValues<Scenario>())
            {
                var left = new XaiverPvpPractice(job.JobRow, scenario);
                var right = new XaiverPvpPractice(job.JobRow, scenario);
                if (scenario == Scenario.Pressure && left.Suggest()?.Move.Kind != Kind.Defense)
                    throw new Exception($"Defense should be first under pressure: {job.Code}");
                while (!left.Finished)
                {
                    if (left.TargetGuarded && left.Suggest()?.Move is { IgnoresGuard: false, Kind: Kind.Setup or Kind.FollowUp or Kind.Finisher or Kind.Finale })
                        throw new Exception($"Demo spends burst into guard: {job.Code}");
                    var a = left.StepDemo();
                    var b = right.StepDemo();
                    if (a is null || a != b || left.Time != right.Time || left.Health != right.Health)
                        throw new Exception($"Non-deterministic or stalled PvP demo: {job.Code}");
                }
                if (left.StepDemo() is not null || !right.Finished || left.Time > XaiverPvpPractice.Duration ||
                    left.TargetScore <= 0 || left.TargetScore != right.TargetScore)
                    throw new Exception($"Simulation must be bounded and yield a reproducible score: {job.Code}");
            }
        }

        var ninja = new XaiverPvpPractice(30, Scenario.Tempo);
        var machinist = new XaiverPvpPractice(31, Scenario.Tempo);
        if (ninja.StepDemo() is not { Action: "Forked Raiju", Why: var explanation } ||
            !explanation.Contains("先把握干擾", StringComparison.Ordinal) ||
            machinist.StepDemo()?.Action != "Analysis")
            throw new Exception("Job priority differences and trace reasons must survive the demo.");
        var late = new XaiverPvpPractice(38, Scenario.Burst);
        for (var i = 0; i < XaiverPvpPractice.Duration - 2; i++) late.Wait();
        if (late.Suggest()?.Move.Kind == Kind.Setup)
            throw new Exception("Demo must not start a chain that cannot finish before the exercise ends.");

        var guarded = new XaiverPvpPractice(31, Scenario.GuardedTarget);
        guarded.Play(Kind.Setup);
        if (guarded.Play(Kind.FollowUp)?.TargetPoints != 3)
            throw new Exception("Manual choice against Guard must remain possible at half simulated points.");
        var expired = new XaiverPvpPractice(31, Scenario.Burst);
        expired.Play(Kind.Setup);
        for (var i = 0; i < 5; i++) expired.Wait();
        if (expired.Play(Kind.FollowUp) is not null)
            throw new Exception("Expired follow-up should be unavailable.");
        var pressure = new XaiverPvpPractice(31, Scenario.Pressure);
        if (pressure.StepDemo()?.Action != "Guard" || pressure.Health <= 57)
            throw new Exception("Defensive action should alter only the simulated health.");
        var heat = new XaiverPvpPractice(31, Scenario.Burst);
        if (heat.Play(Kind.Wildfire) is not null || heat.Play(Kind.BlazingShot) is not null)
            throw new Exception("MCH burst skills may not be used before Overheated.");
        for (var i = 0; i < 3; i++)
        {
            if (heat.Play(Kind.Filler) is null)
                throw new Exception("MCH filler failed to build charges.");
            while (heat.State.GcdRemaining > 0 && i < 2) heat.Wait();
        }
        if (heat.State.OverheatRemaining != 7 || heat.Suggest()?.Move.Kind != Kind.Wildfire ||
            heat.StepDemo()?.Timing != XaiverPvpPractice.Slot.Ogcd)
            throw new Exception("MCH Wildfire must start in an eligible weave window.");
        if (heat.Play(Kind.Filler) is not null ||
            heat.StepDemo() is not { Kind: Kind.BlazingShot, Timing: XaiverPvpPractice.Slot.IndependentWeaponskill, TargetPoints: 5,
                Before.GcdRemaining: > 0, After.GcdRemaining: 0 })
            throw new Exception("MCH Blazing Shot should make use of Wildfire.");
        while (heat.State.OverheatRemaining > 0) heat.Wait();
        if (heat.Play(Kind.BlazingShot) is not null || heat.Play(Kind.Wildfire) is not null)
            throw new Exception("MCH overheat window must expire.");
        foreach (var sequence in new (uint Job, string[] Names)[]
        {
            (37, ["Gnashing Fang", "Savage Claw", "Wicked Talon"]),
            (25, ["Fire", "Fire III", "Fire IV"]),
            (35, ["Enchanted Riposte", "Enchanted Zwerchhau", "Enchanted Redoublement", "Scorch"]),
            (41, ["Uncoiled Fury", "Uncoiled Twinfang", "Uncoiled Twinblood"])
        })
        {
            var combo = new XaiverPvpPractice(sequence.Job, Scenario.Burst);
            if (combo.DemoChainLength != sequence.Names.Length || combo.Play(Kind.Finisher) is not null ||
                combo.Play(Kind.Finale) is not null)
                throw new Exception($"Unexpected starting combo stage: {sequence.Job}");
            var observed = new List<string>();
            for (var i = 0; i < 14 && observed.Count < sequence.Names.Length; i++)
            {
                var beat = combo.StepDemo();
                if (beat is { Kind: Kind.Setup or Kind.FollowUp or Kind.Finisher or Kind.Finale, Action: { } action })
                    observed.Add(action);
            }
            if (!observed.SequenceEqual(sequence.Names) || combo.NextComboMove is not null)
                throw new Exception($"Multi-step demonstration must finish in order: {sequence.Job}");
        }
        var comboTimeout = new XaiverPvpPractice(37, Scenario.Burst);
        while (comboTimeout.StepDemo()?.Kind != Kind.FollowUp && !comboTimeout.Finished) { }
        if (comboTimeout.NextComboMove?.Kind != Kind.Finisher) throw new Exception("Finisher not armed.");
        while (comboTimeout.State.ComboRemaining > 0) comboTimeout.Wait();
        if (comboTimeout.Play(Kind.Finisher) is not null) throw new Exception("An expired finisher may not be used.");
        var guardPierce = new XaiverPvpPractice(41, Scenario.GuardedTarget);
        guardPierce.StepDemo();
        if (guardPierce.StepDemo() is not { Kind: Kind.FollowUp, TargetGuarded: true, TargetPoints: 6 } ||
            guardPierce.StepDemo() is not { Kind: Kind.Finisher, TargetGuarded: true, TargetPoints: 7 })
            throw new Exception("Only verified Guard-bypassing steps may be suggested through Guard.");
        var lateRedMage = new XaiverPvpPractice(35, Scenario.Burst);
        while (lateRedMage.Time < XaiverPvpPractice.Duration - 8) lateRedMage.Wait();
        if (lateRedMage.Suggest()?.Move.Kind == Kind.Setup)
            throw new Exception("The demo may not start a four-step chain when its last GCD is outside the exercise.");

        var unsupported = false;
        try { _ = new XaiverPvpPractice(36, Scenario.Burst); }
        catch (ArgumentOutOfRangeException) { unsupported = true; }
        if (!unsupported) throw new Exception("Limited jobs are not valid simulator profiles.");
    }
}

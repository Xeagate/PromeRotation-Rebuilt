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
            if (options.Count != 5 || options.Select(x => x.Move.Name).Distinct().Count() != 5 ||
                !fingerprints.Add(string.Join("|", options.Select(x => x.Move.Name))))
                throw new Exception($"Incomplete or shared PvP practice set: {job.Code}");
            if (burst.Play(Kind.FollowUp) is not null || burst.Time != 0)
                throw new Exception($"Ungated follow-up: {job.Code}");
            if (burst.Suggest()?.Move.Kind != Kind.Setup ||
                burst.StepDemo()?.Action != options[0].Move.Name ||
                burst.Suggest()?.Move.Kind != Kind.FollowUp ||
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
                    if (left.TargetGuarded && left.Suggest()?.Move.Kind is Kind.Setup or Kind.FollowUp)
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

        var guarded = new XaiverPvpPractice(31, Scenario.GuardedTarget);
        guarded.Play(Kind.Setup);
        if (guarded.Play(Kind.FollowUp)?.TargetPoints != 3)
            throw new Exception("Manual choice against Guard must remain possible at half simulated points.");
        var expired = new XaiverPvpPractice(31, Scenario.Burst);
        expired.Play(Kind.Setup);
        for (var i = 0; i < 4; i++) expired.Wait();
        if (expired.Play(Kind.FollowUp) is not null)
            throw new Exception("Expired follow-up should be unavailable.");
        var pressure = new XaiverPvpPractice(31, Scenario.Pressure);
        if (pressure.StepDemo()?.Action != "Guard" || pressure.Health <= 57)
            throw new Exception("Defensive action should alter only the simulated health.");
        var unsupported = false;
        try { _ = new XaiverPvpPractice(36, Scenario.Burst); }
        catch (ArgumentOutOfRangeException) { unsupported = true; }
        if (!unsupported) throw new Exception("Limited jobs are not valid simulator profiles.");
    }
}

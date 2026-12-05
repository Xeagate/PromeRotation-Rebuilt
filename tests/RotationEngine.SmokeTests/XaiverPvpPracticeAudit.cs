using XaiverRotation.Engine;

namespace XaiverRotation.SmokeTests;

/// <summary>Offline regression audit of synthetic practice scenarios only.</summary>
internal static class XaiverPvpPracticeAudit
{
    public sealed record Result(string Job, XaiverPvpExercise Exercise, int Beats, bool Passed, string? Error);

    public const int ReplaysPerScenario = 2;

    public static IReadOnlyList<Result> RunAll()
    {
        var results = new List<Result>();
        foreach (var job in XaiverPvpCatalog.Jobs)
        foreach (var exercise in Enum.GetValues<XaiverPvpExercise>())
        {
            try
            {
                var first = Run(job.JobRow, exercise);
                var valid = first.Count > 0 && first.Count <= XaiverPvpPractice.Duration;
                for (var replay = 1; replay < ReplaysPerScenario; replay++)
                    valid &= first.SequenceEqual(Run(job.JobRow, exercise));
                results.Add(new(job.Code, exercise, first.Count, valid, valid ? null : "Synthetic trace invariant failed"));
            }
            catch (Exception ex)
            {
                results.Add(new(job.Code, exercise, 0, false, ex.Message));
            }
        }
        return results;
    }

    private static List<XaiverPvpPractice.Beat> Run(uint job, XaiverPvpExercise exercise)
    {
        var session = new XaiverPvpPractice(job, exercise);
        var trace = new List<XaiverPvpPractice.Beat>();
        while (!session.Finished)
        {
            if (trace.Count >= XaiverPvpPractice.Duration)
                throw new InvalidOperationException("Practice exceeded duration");
            var before = session.State;
            var expected = session.Suggest();
            if (expected is { Available: false })
                throw new InvalidOperationException("Suggested skill was unavailable");
            var beat = session.StepDemo() ?? throw new InvalidOperationException("Missing practice beat");
            var after = session.State;
            if (before.Time != trace.Count || after.Time != before.Time + 1 ||
                before != beat.Before || after != beat.After || beat.Action != expected?.Move.Name ||
                beat.Timing != expected?.Move.Timing || beat.Kind != expected?.Move.Kind ||
                after.Resource is < 0 or > XaiverPvpPractice.ResourceCap ||
                after.Health is < 0 or > 100 || after.Weaves is < 0 or > XaiverPvpPractice.MaxWeaves ||
                (beat.Timing == XaiverPvpPractice.Slot.Gcd && before.GcdRemaining > 0) ||
                (beat.Timing is (XaiverPvpPractice.Slot.Ogcd or XaiverPvpPractice.Slot.IndependentWeaponskill) && before.GcdRemaining > 0 &&
                    before.Weaves >= XaiverPvpPractice.MaxWeaves) ||
                (beat.Kind == XaiverPvpPracticeKind.Setup && (before.WindowRemaining != 0 ||
                    after.Resource != before.Resource - session.JobMechanic.Cost)) ||
                (beat.Kind == XaiverPvpPracticeKind.FollowUp && (before.WindowRemaining <= 0 || after.WindowRemaining != 0)) ||
                (before.Guarded && expected?.Move is { IgnoresGuard: false, Kind:
                    XaiverPvpPracticeKind.Setup or XaiverPvpPracticeKind.FollowUp or
                    XaiverPvpPracticeKind.Finisher or XaiverPvpPracticeKind.Finale or
                    XaiverPvpPracticeKind.Wildfire or XaiverPvpPracticeKind.BlazingShot }) ||
                (beat.Kind is XaiverPvpPracticeKind.Finisher or XaiverPvpPracticeKind.Finale && beat.Kind != before.PendingCombo) ||
                (beat.Kind is XaiverPvpPracticeKind.Wildfire or XaiverPvpPracticeKind.BlazingShot &&
                    (before.OverheatRemaining == 0 || before.WindowRemaining > 0)))
                throw new InvalidOperationException($"Invalid synthetic transition at beat {before.Time}");
            trace.Add(beat);
        }
        return trace;
    }
}

namespace XaiverRotation.Engine;

/// <summary>Offline regression audit of synthetic practice scenarios only.</summary>
public static class XaiverPvpPracticeAudit
{
    public sealed record Result(string Job, XaiverPvpExercise Exercise, int Beats, bool Passed, string? Error);

    public static IReadOnlyList<Result> RunAll()
    {
        var results = new List<Result>();
        foreach (var job in XaiverPvpCatalog.Jobs)
        foreach (var exercise in Enum.GetValues<XaiverPvpExercise>())
        {
            try
            {
                var first = Run(job.JobRow, exercise);
                var second = Run(job.JobRow, exercise);
                var valid = first.SequenceEqual(second) &&
                    first.Count > 0 && first.Count <= XaiverPvpPractice.Duration &&
                    first.Select((beat, index) => beat.Time == index && beat.HealthBefore is >= 0 and <= 100).All(x => x);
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
            var beat = session.StepDemo() ?? throw new InvalidOperationException("Missing practice beat");
            trace.Add(beat);
        }
        return trace;
    }
}

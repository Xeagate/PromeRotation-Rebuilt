using XaiverRotation.Engine;

namespace XaiverRotation.SmokeTests;

internal static class XaiverJobOptionsTests
{
    internal static void Run()
    {
        var target = new Dictionary<uint, XaiverTargetPriority> { [31] = XaiverTargetPriority.LowestHpPercent, [21] = XaiverTargetPriority.Manual };
        var tn = new Dictionary<uint, bool> { [30] = false, [22] = true, [31] = true };
        var disabled = new Dictionary<uint, HashSet<uint>> { [31] = [16498], [30] = [2260], [0] = [42], [99] = [43] };
        var jobs = XaiverRoleLab.Jobs;
        if (jobs.Count != 21) throw new Exception("Job options must be assignable to all 21 standard jobs.");
        foreach (var job in jobs)
        {
            var priority = XaiverJobOptions.TargetPriority(job.Row, XaiverTargetPriority.LowestHp, target);
            if (priority != (job.Row == 31 ? XaiverTargetPriority.LowestHpPercent : XaiverTargetPriority.LowestHp))
                throw new Exception($"Target settings leaked or invalid override won for {job.Code}.");
            if (XaiverJobOptions.TrueNorth(job.Row, false, tn) != (job.Row == 22))
                throw new Exception($"True North override applied to the wrong job: {job.Code}.");
        }
        if (XaiverJobOptions.TrueNorth(30, true, tn) ||
            !XaiverJobOptions.TrueNorth(30, true, null) ||
            XaiverJobOptions.TargetPriority(0, XaiverTargetPriority.Manual, target) != XaiverTargetPriority.HighestHp)
            throw new Exception("Legacy fallback or explicit opt-out failed.");
        if (!XaiverJobOptions.ClearDisabledSkills(disabled, 31) || XaiverJobOptions.ClearDisabledSkills(disabled, 31) ||
            XaiverJobOptions.ClearDisabledSkills(disabled, 0) || XaiverJobOptions.ClearDisabledSkills(disabled, 99) ||
            XaiverSkillSwitches.Allows(disabled, 30, 2260) || !XaiverSkillSwitches.Allows(disabled, 31, 16498))
            throw new Exception("Per-job reset affected the wrong switches.");
        Console.WriteLine("PASS: job options fallback, 21-job isolation, and selected-job action reset.");
    }
}

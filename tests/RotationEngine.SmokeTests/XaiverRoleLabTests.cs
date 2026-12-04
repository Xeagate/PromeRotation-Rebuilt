using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverRoleLabTests
{
    public static void Run()
    {
        var jobs = XaiverRoleLab.Jobs;
        if (jobs.Count != 21 || jobs.Select(j => j.Row).Distinct().Count() != 21 ||
            jobs.Count(j => j.Capability == XaiverJobCapability.Offline) != 0 ||
            jobs.Count(j => j.Capability == XaiverJobCapability.ReadOnly) != 0 ||
            !jobs.Where(j => j.Capability == XaiverJobCapability.ManualStart).Select(j => j.Row).ToHashSet().SetEquals(new uint[] { 19, 20, 21, 22, 23, 24, 25, 27, 28, 30, 31, 32, 33, 34, 35, 37, 38, 39, 40, 41, 42 }) ||
            XaiverRoleLab.Find(0).Capability != XaiverJobCapability.Unsupported)
            throw new Exception("Job coverage or capability labels are inconsistent.");
        var basic = new XaiverRoleLabInput(true, true, false, true, true, true, true);
        foreach (var job in jobs.Where(XaiverRoleLab.CanSimulate))
        {
            foreach (var area in new[] { false, true })
            {
                var p = XaiverRoleLab.EvaluateJob(job.Row, basic with { Area = area });
                if (p.Gcd == "None" && p.OffGcd == "None")
                    throw new Exception("Default lab fixture yielded no suggestion for " + job.Code);
            }
            foreach (var off in new[] { basic with { InCombat = false }, basic with { SampleReadiness = false },
                         basic with { GcdReady = false, CanWeave = false } })
            {
                var p = XaiverRoleLab.EvaluateJob(job.Row, off);
                if (p.Gcd != "None" || p.OffGcd != "None")
                    throw new Exception("Lab readiness gate failed for " + job.Code);
            }
        }
        var war = XaiverRoleLab.EvaluateJob(21, basic with { ResourceOverride = 50, Burst = false });
        var low = XaiverRoleLab.EvaluateJob(21, basic with { ResourceOverride = 49, Burst = false });
        if (war.Gcd != "BeastSingleSpender" || low.Gcd != "SingleCombo")
            throw new Exception("Warrior gauge boundary changed.");
        var rdm = XaiverRoleLab.EvaluateJob(35, basic with { ResourceOverride = 50 });
        var rdmLow = XaiverRoleLab.EvaluateJob(35, basic with { ResourceOverride = 49 });
        if (rdm.Gcd != "MeleeStarter" || rdmLow.Gcd != "SingleFiller")
            throw new Exception("Red Mage mana boundary changed.");
    }
}

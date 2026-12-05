using XaiverRotation.Engine;
using Kind = XaiverRotation.Engine.XaiverPvpPracticeKind;
using Slot = XaiverRotation.Engine.XaiverPvpPractice.Slot;

namespace XaiverRotation.SmokeTests;

internal static class XaiverPvpJobMechanicTests
{
    // Expected opener pair and synthetic slot classification are independent of the production table.
    private static readonly (string Job, string Setup, string Follow, Slot Start, Slot End)[] Cases =
    [
        ("PLD", "Imperator", "Confiteor", Slot.Gcd, Slot.Gcd),
        ("WAR", "Primal Rend", "Primal Ruination", Slot.Gcd, Slot.Gcd),
        ("DRK", "Salted Earth", "Salt and Darkness", Slot.Ogcd, Slot.Ogcd),
        ("GNB", "Gnashing Fang", "Savage Claw", Slot.Gcd, Slot.Gcd),
        ("WHM", "Seraph Strike", "Glare IV", Slot.Ogcd, Slot.Gcd),
        ("SCH", "Biolysis", "Deployment Tactics", Slot.Gcd, Slot.Ogcd),
        ("AST", "Macrocosmos", "Microcosmos", Slot.Gcd, Slot.Ogcd),
        ("SGE", "Eukrasia", "Eukrasian Dosis III", Slot.Ogcd, Slot.Gcd),
        ("MNK", "Leaping Opo", "Rising Raptor", Slot.Gcd, Slot.Gcd),
        ("DRG", "Geirskogul", "Nastrond", Slot.Ogcd, Slot.Ogcd),
        ("NIN", "Three Mudra", "Hyosho Ranryu", Slot.Ogcd, Slot.Gcd),
        ("SAM", "Ogi Namikiri", "Kaeshi: Namikiri", Slot.Gcd, Slot.Gcd),
        ("RPR", "Grim Swathe", "Executioner's Guillotine", Slot.Ogcd, Slot.Gcd),
        ("VPR", "Uncoiled Fury", "Uncoiled Twinfang", Slot.Gcd, Slot.Ogcd),
        ("BRD", "Apex Arrow", "Blast Arrow", Slot.Gcd, Slot.Gcd),
        ("MCH", "Analysis", "Drill", Slot.Ogcd, Slot.Gcd),
        ("DNC", "Honing Dance", "Honing Ovation", Slot.Gcd, Slot.Gcd),
        ("BLM", "Fire", "Fire III", Slot.Gcd, Slot.Gcd),
        ("SMN", "Crimson Cyclone", "Crimson Strike", Slot.Gcd, Slot.Gcd),
        ("RDM", "Enchanted Riposte", "Enchanted Zwerchhau", Slot.Gcd, Slot.Gcd),
        ("PCT", "Subtractive Palette", "Comet in Black", Slot.Ogcd, Slot.Gcd)
    ];

    internal static void Run()
    {
        Check(Cases.Select(c => c.Job).ToHashSet().SetEquals(XaiverPvpCatalog.Jobs.Select(j => j.Code)), "job coverage");
        var resources = new HashSet<string>();
        foreach (var c in Cases)
        {
            var job = XaiverPvpCatalog.Jobs.Single(j => j.Code == c.Job);
            var run = new XaiverPvpPractice(job.JobRow, XaiverPvpExercise.Burst);
            var profile = run.JobMechanic;
            Check(resources.Add(profile.Resource), c.Job + " distinct resource");
            Check(run.Play(Kind.FollowUp) is null, c.Job + " status precondition");
            var first = run.Play(Kind.Setup);
            Check(first is not null && first.Action == c.Setup && first.Timing == c.Start &&
                run.SetupActive && run.Resource == profile.Initial - profile.Cost, c.Job + " setup spend");
            Check(run.Play(Kind.Setup) is null, c.Job + " no overwrite");
            if (c.Start == Slot.Gcd)
                Check(run.Play(Kind.Filler) is null && run.State.GcdRemaining == 2, c.Job + " GCD lock");

            XaiverPvpPractice.Beat? follow = null;
            while (run.SetupActive && follow is null)
            {
                follow = run.Play(Kind.FollowUp);
                if (follow is null) run.Wait();
            }
            Check(follow is not null && follow.Action == c.Follow && follow.Timing == c.End &&
                !run.SetupActive && run.Play(Kind.FollowUp) is null, c.Job + " exact follow-up");
            while (run.Time < 8) run.Wait();
            Check(run.Play(Kind.Setup) is null && run.Resource < profile.Cost, c.Job + " resource threshold distinct from cooldown");
            while (!run.Finished)
            {
                var before = run.Resource;
                if (run.Play(Kind.Filler) is null) run.Wait();
                else Check(run.Resource == Math.Min(100, before + profile.Gain), c.Job + " buildup and clamp");
            }
            if (c.Job != "MCH") Check(run.Resource == 100, c.Job + " exercise reaches resource cap");
            else
            {
                var cap = new XaiverPvpPractice(job.JobRow, XaiverPvpExercise.Burst);
                cap.Play(Kind.Filler);
                while (cap.State.GcdRemaining > 0) cap.Wait();
                Check(cap.Play(Kind.Filler)?.After.Resource == 100, c.Job + " separate resource cap before transformation");
            }
        }

        var drk = new XaiverPvpPractice(32, XaiverPvpExercise.Burst);
        Check(drk.Play(Kind.Filler)?.Timing == Slot.Gcd, "DRK anchors a weave window");
        Check(drk.Play(Kind.Setup)?.After.Weaves == 1, "DRK first oGCD");
        var dual = drk.Play(Kind.FollowUp);
        Check(dual?.Before.Weaves == 1 && dual.Before.GcdRemaining == 1 &&
            dual.Timing == Slot.Ogcd && dual.After.GcdRemaining == 0,
            "DRK second oGCD; next beat opens the GCD");

        var pvp = new XaiverPvpPractice(31, XaiverPvpExercise.Pressure);
        var independent = new XaiverPvpPractice(31, XaiverPvpExercise.Pressure);
        Check(pvp.Play(Kind.Defense)?.After.BarrierRemaining > 0 &&
            independent.Time == 0 && independent.State.BarrierRemaining == 0,
            "defense does not leak across independent sessions");
        Console.WriteLine($"PASS: {Cases.Length} PvP job-specific mechanic cases plus weaving and session isolation.");
    }

    private static void Check(bool condition, string reason)
    {
        if (!condition) throw new InvalidOperationException("PvP mechanic: " + reason);
    }
}

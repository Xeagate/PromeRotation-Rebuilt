using XaiverRotation.Engine;

namespace XaiverRotation.SmokeTests;

internal static class XaiverRotationEngineTests
{
    internal static void Run()
    {
        var starters = new Dictionary<string, string>
        {
            ["PLD"] = "Fast Blade", ["WAR"] = "Heavy Swing", ["DRK"] = "Hard Slash", ["GNB"] = "Keen Edge",
            ["WHM"] = "Stone", ["SCH"] = "Ruin", ["AST"] = "Malefic", ["SGE"] = "Dosis",
            ["MNK"] = "Bootshine", ["DRG"] = "True Thrust", ["NIN"] = "Spinning Edge", ["SAM"] = "Hakaze",
            ["RPR"] = "Slice", ["VPR"] = "Steel Fangs", ["BRD"] = "Heavy Shot", ["MCH"] = "Split Shot",
            ["DNC"] = "Cascade", ["BLM"] = "Fire", ["SMN"] = "Ruin", ["RDM"] = "Jolt", ["PCT"] = "Fire in Red"
        };
        var baseRows = new Dictionary<uint, uint>
        {
            [19] = 1, [21] = 3, [24] = 6, [20] = 2, [22] = 4, [30] = 29, [23] = 5, [25] = 7, [27] = 26
        };
        foreach (var profile in XaiverPvpCatalog.Jobs)
        {
            var rules = XaiverRotationEngine.FindPve(profile.JobRow) ?? throw new Exception($"Missing PvE job: {profile.Code}.");
            var expected = profile.Role switch
            {
                XaiverPvpRole.Tank => XaiverPveAdapterKind.Tank,
                XaiverPvpRole.Healer => XaiverPveAdapterKind.Healer,
                XaiverPvpRole.Melee => XaiverPveAdapterKind.Melee,
                XaiverPvpRole.PhysicalRanged when profile.Code == "MCH" => XaiverPveAdapterKind.Machinist,
                XaiverPvpRole.PhysicalRanged => XaiverPveAdapterKind.Ranged,
                XaiverPvpRole.MagicalRanged => XaiverPveAdapterKind.Caster,
                _ => throw new Exception("Unknown PvE adapter.")
            };
            if (rules.JobRow != profile.JobRow || rules.Code != profile.Code || rules.Adapter != expected ||
                rules.StarterAction != starters[profile.Code] ||
                rules.BaseJobRow != baseRows.GetValueOrDefault(profile.JobRow, profile.JobRow) ||
                (rules.TankJob.HasValue != (expected == XaiverPveAdapterKind.Tank)) ||
                rules.ActionNames.Any(string.IsNullOrWhiteSpace) ||
                rules.ActionNames.Distinct(StringComparer.Ordinal).Count() != rules.ActionNames.Count)
                throw new Exception($"Invalid compiled job binding: {profile.Code}.");
            var pvp = XaiverRotationEngine.CreateOfflinePvp(profile.JobRow, XaiverPvpExercise.Burst);
            var replay = XaiverPracticeRouting.CreatePvp(profile.JobRow, XaiverPracticeRules.Pvp, XaiverPvpExercise.Burst);
            if (ReferenceEquals(pvp, replay) || pvp.State != replay.State || pvp.Lesson != replay.Lesson)
                throw new Exception($"Offline state was shared or routed incorrectly: {profile.Code}.");
            if (XaiverRotationEngine.ResolvePractice(profile.JobRow, XaiverPracticeRules.Pvp) != XaiverPracticeBackend.PvpScenarios)
                throw new Exception($"Wrong mode for {profile.Code}.");
        }
        foreach (var bad in new uint[] { 0, 1, 36, uint.MaxValue })
        {
            if (XaiverRotationEngine.FindPve(bad) is not null ||
                XaiverRotationEngine.ResolvePractice(bad, XaiverPracticeRules.Pvp) is not null)
                throw new Exception("Unknown or limited jobs cannot fall back to another job's rotation.");
            try
            {
                _ = XaiverRotationEngine.CreateOfflinePvp(bad, XaiverPvpExercise.Burst);
                throw new Exception("Unknown jobs cannot start offline practice.");
            }
            catch (ArgumentOutOfRangeException) { }
        }
        if (XaiverRotationEngine.ResolvePractice(31, (XaiverPracticeRules)99) is not null)
            throw new Exception("Unsupported modes cannot fall back to native or offline rules.");
        Console.WriteLine("PASS: one compiled dual-mode registry; 21 native bindings and independent offline sessions.");
    }
}

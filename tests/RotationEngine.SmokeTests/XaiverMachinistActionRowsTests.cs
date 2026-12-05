using XaiverRotation.Engine;

namespace XaiverRotation.SmokeTests;

internal static class XaiverMachinistActionRowsTests
{
    internal static void Run()
    {
        var currentSheet = new (uint Row, string Name, uint Job, uint Category, bool Pvp)[]
        {
            (2866, "Split Shot", 31, 96, false), (7411, "Heated Split Shot", 31, 96, false),
            (2868, "Slug Shot", 31, 96, false), (36981, "Excavator", 0, 96, false),
            (8845, "Split Shot", 0, 0, false), (25503, "Blast Charge", 31, 96, true),
            (16501, "Automaton Queen", 31, 96, true), (16499, "Bioblaster", 31, 42, false),
        };
        var verified = currentSheet.Where(r => XaiverMachinistActionRows.Matches(r.Row, r.Name, r.Job, r.Category, r.Pvp))
            .ToDictionary(r => r.Name, r => r.Row);
        if (verified.Count != 4 || !XaiverMachinistActionRows.HasStarter(verified) ||
            verified.ContainsKey("Automaton Queen") || verified.ContainsKey("Bioblaster"))
            throw new Exception("Optional missing or conflicting skills must not prevent a verified Machinist starter.");
        if (!XaiverMachinistActionRows.Matches(2866, "Split Shot", 0, 96, false) ||
            XaiverMachinistActionRows.Matches(2866, "Split Shot", 25, 96, false) ||
            XaiverMachinistActionRows.Matches(2866, "Slug Shot", 31, 96, false) ||
            !XaiverMachinistActionRows.IsAdjustedFamily(2866, 7411, 7411) ||
            !XaiverMachinistActionRows.IsAdjustedFamily(2866, 0, 2866) ||
            XaiverMachinistActionRows.IsAdjustedFamily(2866, 0, 7411) ||
            XaiverMachinistActionRows.IsAdjustedFamily(2866, 7411, 8845) ||
            XaiverMachinistActionRows.IsAdjustedFamily(0, 7411, 7411))
            throw new Exception("Verify Machinist row names, unlock-family adjustment and ownership explicitly.");
        verified.Remove("Split Shot");
        if (XaiverMachinistActionRows.HasStarter(verified))
            throw new Exception("Never arm without a verified player Split Shot.");
        Console.WriteLine("PASS: Machinist activation with partial skill data and strict PvE row verification.");
    }
}

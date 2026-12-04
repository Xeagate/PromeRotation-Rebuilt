using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverTankActionRowsTests
{
    public static void Run()
    {
        if (!XaiverTankActionRows.IsKnownTransformation(19, 25748, 20, "Blade of Faith") ||
            !XaiverTankActionRows.IsKnownTransformation(19, 36922, 20, "Blade of Honor") ||
            !XaiverTankActionRows.IsKnownTransformation(21, 16465, 22, "Inner Chaos") ||
            !XaiverTankActionRows.IsKnownTransformation(32, 36928, 98, "Scarlet Delirium") ||
            !XaiverTankActionRows.IsKnownTransformation(32, 36931, 98, "Impalement") ||
            !XaiverTankActionRows.IsKnownTransformation(37, 16147, 149, "Savage Claw") ||
            !XaiverTankActionRows.IsKnownTransformation(37, 36939, 149, "Lion Heart") ||
            XaiverTankActionRows.IsKnownTransformation(19, 36928, 98, "Scarlet Delirium") ||
            XaiverTankActionRows.IsKnownTransformation(32, 36928, 0, "Scarlet Delirium") ||
            XaiverTankActionRows.IsKnownTransformation(32, 36928, 98, "Comeuppance"))
            throw new Exception("Tank transforms must load when verified; a mismatched row, name or job must remain excluded.");
    }
}

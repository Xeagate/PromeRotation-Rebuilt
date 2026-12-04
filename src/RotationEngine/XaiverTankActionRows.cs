namespace PromeRotation.Rebuilt.Engine;

/// <summary>
/// Transformed PvE tank actions whose Action.ClassJob is zero rather than their owning job.
/// Require an exact row, English name, and job-only ClassJobCategory. The adapter separately excludes PvP.
/// </summary>
public static class XaiverTankActionRows
{
    public static bool IsKnownTransformation(uint job, uint row, uint category, string name) =>
        (job, row, category, name) is
            (19, 25748, 20, "Blade of Faith") or
            (19, 25749, 20, "Blade of Truth") or
            (19, 25750, 20, "Blade of Valor") or
            (19, 36918, 20, "Supplication") or
            (19, 36919, 20, "Sepulchre") or
            (19, 36922, 20, "Blade of Honor") or
            (21, 16463, 22, "Chaotic Cyclone") or
            (21, 16465, 22, "Inner Chaos") or
            (21, 36924, 22, "Primal Wrath") or
            (21, 36925, 22, "Primal Ruination") or
            (32, 36928, 98, "Scarlet Delirium") or
            (32, 36929, 98, "Comeuppance") or
            (32, 36930, 98, "Torcleaver") or
            (32, 36931, 98, "Impalement") or
            (37, 16147, 149, "Savage Claw") or
            (37, 16150, 149, "Wicked Talon") or
            (37, 16156, 149, "Jugular Rip") or
            (37, 16157, 149, "Abdomen Tear") or
            (37, 16158, 149, "Eye Gouge") or
            (37, 25759, 149, "Hypervelocity") or
            (37, 36936, 149, "Fated Brand") or
            (37, 36938, 149, "Noble Blood") or
            (37, 36939, 149, "Lion Heart");
}

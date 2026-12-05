namespace PromeRotation.Rebuilt.Engine;

/// <summary>Verified ranged fallbacks for selected PvE melee kits, never a movement request.</summary>
public static class XaiverMeleeUptime
{
    public static float RangedAnchor(uint job) => job switch
    {
        22 or 30 => 20f, // Piercing Talon / Throwing Dagger and Ninjutsu
        39 => 25f,       // Harvest Moon / Harpe
        _ => 0f,
    };

    public static bool MayUseRangedFiller(uint job, float distance, bool near, bool gcdReady, bool targetEngaged)
        => !near && gcdReady && targetEngaged && RangedAnchor(job) > 0 &&
           float.IsFinite(distance) && distance > 0 && distance <= RangedAnchor(job);

    public static bool MayUseHarvestMoon(bool exactAdjustedAction, bool committedSequence, int soul)
        => exactAdjustedAction && !committedSequence && soul is >= 0 and <= 90;
}

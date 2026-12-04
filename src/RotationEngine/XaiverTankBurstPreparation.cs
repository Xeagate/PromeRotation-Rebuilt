namespace PromeRotation.Rebuilt.Engine;

public static class XaiverTankBurstPreparation
{
    public static bool MaySpendInfuriate(int gauge, int charges, int maxCharges,
        bool nascentChaos, bool innerRelease, bool berserk, bool surgingTempest)
        => gauge is >= 0 and <= 50 && charges > 0 && maxCharges > 0 && charges <= maxCharges &&
           !nascentChaos && (charges == maxCharges && !innerRelease ||
                            berserk || innerRelease && surgingTempest);

    // Bloodfest raises the cap for 30 seconds and adds one full BASE gauge without overwriting it.
    public static int NormalCartridgeCapacity(int level) => level >= 88 ? 3 : level >= 30 ? 2 : 0;

    public static int LiveCartridgeCapacity(int level, int observedAmmo, bool bloodfestActive)
    {
        var normal = NormalCartridgeCapacity(level);
        // The gauge may update a frame before the Bloodfest status list.
        return level >= 76 && (bloodfestActive || observedAmmo > normal) ? normal * 2 : normal;
    }

    public static bool MayUseBloodfest(int level, int observedAmmo, bool bloodfestActive) =>
        level >= 76 && !bloodfestActive && observedAmmo >= 0 && observedAmmo <= NormalCartridgeCapacity(level);

    public static bool MayStartWarriorBurst(bool canEstablishTempest, bool hasTempest) =>
        !canEstablishTempest || hasTempest;

    public static bool ProcExpiresBeforeNextGcd(float seconds, float gcdSeconds) =>
        float.IsFinite(seconds) && seconds > 0 && float.IsFinite(gcdSeconds) &&
        gcdSeconds is >= 0.5f and <= 5 && seconds <= gcdSeconds + .35f;

    public static bool MayUseGoringBlade(bool area, float readySeconds, bool fightOrFlight, float gcdSeconds) =>
        !area && float.IsFinite(readySeconds) && readySeconds > 0 && (fightOrFlight ||
            float.IsFinite(gcdSeconds) && gcdSeconds > 0 && readySeconds <= gcdSeconds + .35f);

    public static bool ShouldApplyDarkside(bool hasDarkside, int mp, bool darkArts, int defensiveReserve) =>
        !hasDarkside && (darkArts || (defensiveReserve is >= 0 and <= 7000 && mp >= defensiveReserve + 3000));

    public static (string Root, string Next)? GunbreakerNativeCombo(int ammoComboStep) => ammoComboStep switch
    {
        1 => ("Gnashing Fang", "Savage Claw"),
        2 => ("Gnashing Fang", "Wicked Talon"),
        3 => ("Reign of Beasts", "Noble Blood"),
        4 => ("Reign of Beasts", "Lion Heart"),
        _ => null,
    };

    public static bool ShouldDelayNoMercyForCartridge(int level, int ammo, bool refillReady, bool provenGeneratorNext) =>
        level >= 30 && ammo == 0 && !refillReady && provenGeneratorNext;

    public static bool MayUseRangedAnchor(float hitboxDistance, float maxRange, bool targetAlreadyFighting) =>
        targetAlreadyFighting && float.IsFinite(hitboxDistance) && float.IsFinite(maxRange) &&
        hitboxDistance >= 0 && maxRange is > 0 and <= 25 && hitboxDistance <= maxRange;

    // This is for banking Hypervelocity/Fated Brand under No Mercy, NOT for making room for Bloodfest itself.
    public static bool ShouldCreateCartridgeSpace(int gauge, int capacity,
        bool noMercyActive, float noMercyCooldown, float bloodfestCooldown)
        => capacity is 2 or 3 && gauge >= capacity - 1 && gauge <= capacity &&
           !noMercyActive && Soon(noMercyCooldown) && Soon(bloodfestCooldown);

    private static bool Soon(float seconds) => float.IsFinite(seconds) && seconds is >= 0 and <= 5;
}

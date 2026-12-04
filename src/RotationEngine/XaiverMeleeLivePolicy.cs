namespace PromeRotation.Rebuilt.Engine;

public enum XaiverMudraProgress { Inactive, AwaitingFirst, AwaitingSecond, AwaitingSingle }
public enum XaiverMudraDecision { Wait, EnterTen, EnterChi, Cast, Reject }

public static class XaiverMeleeLivePolicy
{
    public static bool CanGainNinkiFromMug(int ninki) => ninki is >= 0 and <= 60;

    public const float ViperBuffFloorSeconds = 11f;
    public const float ReaperDesignFloorSeconds = 9f;
    private const float ImminentBuffSeconds = 8f;
    private const float ExpiringFreeSpenderSeconds = 4f;

    // Only hold for a confirmed, enabled cooldown that's actively ticking; never infer a window
    // from elapsed combat time, an unknown cooldown, or a skill the player has disabled.
    private static bool BuffComingSoon(float? seconds) => seconds is > 0 and <= ImminentBuffSeconds;

    public static bool CanStartViperReawaken(int offering, float freeSeconds,
        float? serpentIreCooldown, float? huntersInstinctSeconds, float? swiftscaledSeconds)
    {
        if (offering < 50 && freeSeconds <= 0) return false;
        // Refresh buff coverage before starting a sequence. Null means the player has
        // disabled the selected route's refresh action, not that the status has expired.
        bool freeExpiring = freeSeconds is > 0 and <= ExpiringFreeSpenderSeconds;
        var coverage = freeExpiring ? 1f : ViperBuffFloorSeconds;
        if ((huntersInstinctSeconds is float hunters && hunters < coverage) ||
            (swiftscaledSeconds is float swift && swift < coverage)) return false;
        return freeSeconds > 0 || offering >= 100 || !BuffComingSoon(serpentIreCooldown);
    }

    public static bool CanStartReaperEnshroud(int shroud, float freeSeconds,
        float? arcaneCircleCooldown, float arcaneCircleSeconds, float? deathsDesignSeconds,
        bool hasSoulFinisher, bool hasPerfectio)
    {
        if (shroud < 50 && freeSeconds <= 0 || hasSoulFinisher || hasPerfectio) return false;
        if (deathsDesignSeconds is float design && design < ReaperDesignFloorSeconds) return false;
        return arcaneCircleSeconds > 0 || shroud >= 100 ||
            freeSeconds is > 0 and <= ExpiringFreeSpenderSeconds || !BuffComingSoon(arcaneCircleCooldown);
    }

    public static bool CanUseDragoonLanceCharge(float? litanyCooldown) =>
        litanyCooldown is not (> 0 and <= 6f);

    public static string SamuraiAoeFinisher(float fugetsuSeconds, float fukaSeconds, bool hasGetsu, bool hasKa)
    {
        if (fugetsuSeconds < 5f && fugetsuSeconds <= fukaSeconds) return "Mangetsu";
        if (fukaSeconds < 5f) return "Oka";
        if (!hasGetsu) return "Mangetsu";
        if (!hasKa) return "Oka";
        return fugetsuSeconds <= fukaSeconds ? "Mangetsu" : "Oka";
    }

    public static string? ViperTributeAction(int level, int tribute)
    {
        if (level < 90 || level > 100) return null;
        var total = level >= 96 ? 5 : 4;
        if (tribute < 1 || tribute > total) return null;
        return (total - tribute) switch
        {
            0 => "First Generation", 1 => "Second Generation", 2 => "Third Generation",
            3 => "Fourth Generation", 4 => "Ouroboros", _ => null,
        };
    }

    /// <summary>Requires the actual client-adjusted spell at each confirmed mudra boundary.</summary>
    public static XaiverMudraDecision NextMudra(XaiverMudraProgress progress, bool area, string observed)
    {
        if (observed == "Rabbit Medium") return XaiverMudraDecision.Reject;
        return progress switch
        {
            XaiverMudraProgress.AwaitingSingle when observed == "Fuma Shuriken" => XaiverMudraDecision.Cast,
            XaiverMudraProgress.AwaitingSingle when observed == "Ninjutsu" => XaiverMudraDecision.Wait,
            XaiverMudraProgress.AwaitingFirst when observed == "Fuma Shuriken" =>
                area ? XaiverMudraDecision.EnterTen : XaiverMudraDecision.EnterChi,
            XaiverMudraProgress.AwaitingSecond when observed == (area ? "Katon" : "Raiton") =>
                XaiverMudraDecision.Cast,
            XaiverMudraProgress.AwaitingFirst when observed == "Ninjutsu" => XaiverMudraDecision.Wait,
            XaiverMudraProgress.AwaitingSecond when observed == "Fuma Shuriken" => XaiverMudraDecision.Wait,
            XaiverMudraProgress.Inactive => XaiverMudraDecision.Wait,
            _ => XaiverMudraDecision.Reject,
        };
    }
}

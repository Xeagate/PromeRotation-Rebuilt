namespace PromeRotation.Rebuilt.Engine;

public enum XaiverMudraProgress { Inactive, AwaitingFirst, AwaitingSecond, AwaitingSingle }
public enum XaiverMudraDecision { Wait, EnterTen, EnterChi, Cast, Reject }

public static class XaiverMeleeLivePolicy
{
    public static bool CanGainNinkiFromMug(int ninki) => ninki is >= 0 and <= 60;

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

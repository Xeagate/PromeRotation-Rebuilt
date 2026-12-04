namespace PromeRotation.Rebuilt.Engine;

public enum XaiverMudraProgress { Inactive, AwaitingFirst, AwaitingSecond }
public enum XaiverMudraDecision { Wait, EnterTen, EnterChi, Cast, Reject }

public static class XaiverMeleeLivePolicy
{
    /// <summary>Requires the actual client-adjusted spell at each confirmed mudra boundary.</summary>
    public static XaiverMudraDecision NextMudra(XaiverMudraProgress progress, bool area, string observed)
    {
        if (observed == "Rabbit Medium") return XaiverMudraDecision.Reject;
        return progress switch
        {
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

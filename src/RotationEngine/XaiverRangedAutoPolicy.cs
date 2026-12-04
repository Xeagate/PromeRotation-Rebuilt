namespace PromeRotation.Rebuilt.Engine;

public static class XaiverRangedAutoPolicy
{
    public static bool MayFinishDance(string adjustedFinish, int stepCount) => adjustedFinish switch
    {
        "Standard Finish" or "Double Standard Finish" => stepCount == 2,
        "Technical Finish" or "Quadruple Technical Finish" => stepCount == 4,
        _ => false,
    };

    public static XaiverBardAction NextSong(string lastSong, IReadOnlySet<XaiverBardAction> ready)
    {
        var order = lastSong switch
        {
            "Wanderer" => new[] { XaiverBardAction.MagesBallad, XaiverBardAction.ArmysPaeon },
            "Mage" => new[] { XaiverBardAction.ArmysPaeon, XaiverBardAction.WanderersMinuet },
            "Army" => new[] { XaiverBardAction.WanderersMinuet, XaiverBardAction.MagesBallad },
            _ => new[] { XaiverBardAction.WanderersMinuet, XaiverBardAction.MagesBallad, XaiverBardAction.ArmysPaeon },
        };
        return order.FirstOrDefault(ready.Contains);
    }
}

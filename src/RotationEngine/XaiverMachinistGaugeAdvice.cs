namespace PromeRotation.Rebuilt.Engine;

/// <summary>Resource-based hints. Skill readiness is outside the gauge observation.</summary>
public static class XaiverMachinistGaugeAdvice
{
    public static string? ForHeat(int level, int heat, bool overheated)
    {
        if (overheated)
            return level >= 68 ? "Overheat: consider Blazing Shot for a single target."
                : level >= 35 ? "Overheat: consider Heat Blast for a single target." : null;
        return level >= 30 && heat is >= 50 and <= 100
            ? "Heat can pay for Hypercharge. Check the hotbar before using it." : null;
    }

    public static string? ForBattery(int level, int battery, bool robotActive)
    {
        if (robotActive || battery is < 50 or > 100)
            return null;
        return level >= 80 ? "Battery can deploy Automaton Queen."
            : level >= 40 ? "Battery can deploy Rook Autoturret." : null;
    }
}

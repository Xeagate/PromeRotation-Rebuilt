namespace PromeRotation.Rebuilt.Engine;

/// <summary>A named, ordered in-combat opener. Uses no countdown, timer-based submissions or imported actions.</summary>
public static class XaiverInCombatOpener
{
    public const long LatestStartMilliseconds = 5_000;
    public const string MachinistTitle = "機工士：滿等單體工具起手";

    public static IReadOnlyList<XaiverMachinistOpener> MachinistSequence { get; } =
        Array.AsReadOnly(new[] { XaiverMachinistOpener.AirAnchor, XaiverMachinistOpener.Drill,
            XaiverMachinistOpener.ChainSaw, XaiverMachinistOpener.Excavator });

    public static string Label(XaiverMachinistOpener step) => step switch
    {
        XaiverMachinistOpener.AirAnchor => "空氣錨",
        XaiverMachinistOpener.Drill => "鑽頭",
        XaiverMachinistOpener.ChainSaw => "迴轉飛鋸",
        XaiverMachinistOpener.Excavator => "掘進機",
        _ => "無"
    };

    public static XaiverMachinistOpener NextMachinist(XaiverMachinistOpener step)
    {
        for (var i = 0; i + 1 < MachinistSequence.Count; i++)
            if (MachinistSequence[i] == step) return MachinistSequence[i + 1];
        return XaiverMachinistOpener.Done;
    }
}

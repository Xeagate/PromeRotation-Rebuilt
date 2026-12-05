namespace XaiverRotation.Engine;

#region PvE

public static partial class XaiverCasterRotation
{
    public static XaiverCasterPlan EvaluatePictomancer(XaiverCasterState state,
        int palette, int whitePaint, bool blackPaint, bool monochrome, bool freeSubtractivePalette)
    {
        ValidateGauge(palette, 100);
        ValidateGauge(whitePaint, 5);
        if (!CanEvaluate(state)) return default;
        var gcd = blackPaint && monochrome ? FirstReady(state, XaiverCasterIntent.CometInBlack)
            : whitePaint == 5 && !monochrome ? FirstReady(state, XaiverCasterIntent.HolyInWhite) : default;
        var offGcd = state.BurstWindow ? FirstReady(state, XaiverCasterIntent.StarryMuse) : default;
        if (offGcd == XaiverCasterIntent.None && !monochrome && (palette >= 50 || freeSubtractivePalette))
            offGcd = FirstReady(state, XaiverCasterIntent.SubtractivePalette);
        return Finish(state, gcd, offGcd);
    }
}

public static partial class XaiverRotationEngine
{
    private static JobRotation BuildPCTRotation() => Job(
        42, "PCT", XaiverPveAdapterKind.Caster, 42,
        ["Fire in Red","Aero in Green","Water in Blue","Fire II in Red","Aero II in Green","Water II in Blue",
            "Blizzard in Cyan","Stone in Yellow","Thunder in Magenta","Blizzard II in Cyan","Stone II in Yellow","Thunder II in Magenta",
            "Holy in White","Comet in Black","Subtractive Palette","Creature Motif","Pom Motif","Wing Motif","Claw Motif","Maw Motif",
            "Weapon Motif","Hammer Motif","Landscape Motif","Starry Sky Motif",
            "Living Muse","Pom Muse","Winged Muse","Clawed Muse","Fanged Muse",
            "Steel Muse","Striking Muse","Scenic Muse","Starry Muse","Mog of the Ages","Retribution of the Madeen",
            "Hammer Stamp","Hammer Brush","Polishing Hammer","Star Prism","Rainbow Drip"], XaiverPvpPractice.BuildPCTPvP());
}

#endregion

#region PvP Offline

public sealed partial class XaiverPvpPractice
{
    internal static JobRules BuildPCTPvP() => new(
        Job("Subtractive Palette", "Comet in Black", "Comet", "Tempera Coat", "Fire in Red",
            Focus.Chain, "練習確認減色後的後續狀態，保留自身護盾處理壓力。", delay: 1, safety: 77),
        new("調色能量", "減色混合中", 60, 50, 22, Slot.Ogcd, Slot.Gcd, Slot.Gcd));
}

#endregion

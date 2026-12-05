namespace XaiverRotation.Engine;

#region PvE

public static partial class XaiverMeleeRotation
{
    private static XaiverMeleeIntent NinjaGcd(XaiverMeleeState state)
    {
        var ready = state.Ready;
        return FirstReady(ready, XaiverMeleeIntent.Ninjutsu);
    }

    private static XaiverMeleeIntent NinjaOffGcd(XaiverMeleeState state)
    {
        var ready = state.Ready;
        if (state.PrimaryResource >= 50 && state.BurstWindow && ready.Contains(XaiverMeleeIntent.Bunshin))
            return XaiverMeleeIntent.Bunshin;
        if (state.PrimaryResource >= (state.BurstWindow ? 50 : 90))
            return Mode(state, XaiverMeleeIntent.SingleNinki, XaiverMeleeIntent.AreaNinki);
        return XaiverMeleeIntent.None;
    }
}

public static partial class XaiverRotationEngine
{
    private static JobRotation BuildNINRotation() => Job(
        30, "NIN", XaiverPveAdapterKind.Melee, 29,
        ["Spinning Edge","Gust Slash","Aeolian Edge","Armor Crush","Death Blossom","Hakke Mujinsatsu","Ten","Chi","Jin","Kassatsu","Ninjutsu",
            "Fuma Shuriken","Raiton","Katon","Hyosho Ranryu","Goka Mekkyaku","Suiton","Huton","Trick Attack","Kunai's Bane","Rabbit Medium","Bhavacakra","Zesho Meppo","Hellfrog Medium","Deathfrog Medium","Bunshin","Mug","Dokumori","Dream Within a Dream","Assassinate","Phantom Kamaitachi","Fleeting Raiju","Doton","Ten Chi Jin","Tenri Jindo","Meisui","Throwing Dagger"], XaiverPvpPractice.BuildNINPvP());
}

#endregion

#region PvP Offline

public sealed partial class XaiverPvpPractice
{
    internal static JobRules BuildNINPvP() => new(
        Job("Three Mudra", "Hyosho Ranryu", "Forked Raiju", "Huton", "Spinning Edge",
            Focus.Intercept, "在適合的時機先牽制，再用三印起手；延誤不能重複消耗窗口。", delay: 1, safety: 68),
        new("印能", "強化忍術就緒", 65, 50, 20, Slot.Ogcd, Slot.Gcd, Slot.Gcd));
}

#endregion

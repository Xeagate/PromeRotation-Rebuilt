using T = XaiverRotation.Engine.XaiverTankIntent;
using H = XaiverRotation.Engine.XaiverHealerIntent;
using C = XaiverRotation.Engine.XaiverCasterIntent;
using M = XaiverRotation.Engine.XaiverMeleeIntent;

namespace XaiverRotation.Engine;

public enum XaiverJobCapability { Unsupported, Offline, ReadOnly, ManualStart }

public readonly record struct XaiverJobEntry(uint Row, string Code, string Role, XaiverJobCapability Capability);

public readonly record struct XaiverRoleLabInput(
    bool InCombat, bool HasTarget, bool Area, bool Burst, bool GcdReady,
    bool CanWeave, bool SampleReadiness, bool HealingNeeded = true, int ResourceOverride = -1);

public readonly record struct XaiverRoleLabResult(string Gcd, string OffGcd, string Scenario);

/// <summary>Sample fixtures only; readiness, resources, and party HP never come from the game.</summary>
public static class XaiverRoleLab
{
    public static IReadOnlyList<XaiverJobEntry> Jobs { get; } = Array.AsReadOnly<XaiverJobEntry>(
    [
        new(19, "PLD", "Tank", XaiverJobCapability.ManualStart),
        new(21, "WAR", "Tank", XaiverJobCapability.ManualStart),
        new(32, "DRK", "Tank", XaiverJobCapability.ManualStart),
        new(37, "GNB", "Tank", XaiverJobCapability.ManualStart),
        new(24, "WHM", "Healer", XaiverJobCapability.ManualStart),
        new(28, "SCH", "Healer", XaiverJobCapability.ManualStart),
        new(33, "AST", "Healer", XaiverJobCapability.ManualStart),
        new(40, "SGE", "Healer", XaiverJobCapability.ManualStart),
        new(20, "MNK", "Melee", XaiverJobCapability.ManualStart),
        new(22, "DRG", "Melee", XaiverJobCapability.ManualStart),
        new(30, "NIN", "Melee", XaiverJobCapability.ManualStart),
        new(34, "SAM", "Melee", XaiverJobCapability.ManualStart),
        new(39, "RPR", "Melee", XaiverJobCapability.ManualStart),
        new(41, "VPR", "Melee", XaiverJobCapability.ManualStart),
        new(23, "BRD", "Physical ranged", XaiverJobCapability.ManualStart),
        new(31, "MCH", "Physical ranged", XaiverJobCapability.ManualStart),
        new(38, "DNC", "Physical ranged", XaiverJobCapability.ManualStart),
        new(25, "BLM", "Caster", XaiverJobCapability.ManualStart),
        new(27, "SMN", "Caster", XaiverJobCapability.ManualStart),
        new(35, "RDM", "Caster", XaiverJobCapability.ManualStart),
        new(42, "PCT", "Caster", XaiverJobCapability.ManualStart),
    ]);

    public static bool CanSimulate(XaiverJobEntry entry) =>
        entry.Role is "Tank" or "Healer" or "Caster" or "Melee" || entry.Row is 23 or 38;

    public static XaiverJobEntry Find(uint jobRow) => Jobs.FirstOrDefault(x => x.Row == jobRow);

    public static XaiverRoleLabResult EvaluateJob(uint jobRow, XaiverRoleLabInput i)
    {
        var job = Find(jobRow);
        return job.Role switch
        {
            "Tank" => Tank(job.Code, i),
            "Healer" => Healer(job.Code, i),
            "Caster" => Caster(job.Code, i),
            "Melee" => Melee(job.Code, i),
            "Physical ranged" when job.Row == 23 => Bard(i),
            "Physical ranged" when job.Row == 38 => Dancer(i),
            _ => throw new ArgumentOutOfRangeException(nameof(jobRow), "Select an offline role fixture.")
        };
    }

    private static XaiverRoleLabResult Bard(XaiverRoleLabInput input)
    {
        var soulVoice = Resource(input, 100, 80);
        var ready = Sample(input, new[] { XaiverBardAction.SingleFiller, XaiverBardAction.AreaFiller,
            XaiverBardAction.ApexArrow, XaiverBardAction.EmpyrealArrow });
        var plan = XaiverRangedRotation.EvaluateBard(input.InCombat, input.HasTarget, input.Area,
            input.GcdReady, input.CanWeave, input.Burst, soulVoice, 0, false, ready);
        return new(plan.Gcd.ToString(), plan.OffGcd.ToString(), $"靈魂之聲：{soulVoice}/100；範例未包含歌曲切換或持續傷害。");
    }

    private static XaiverRoleLabResult Dancer(XaiverRoleLabInput input)
    {
        var esprit = Resource(input, 100, 50);
        var ready = Sample(input, new[] { XaiverDancerAction.SingleCombo, XaiverDancerAction.AreaCombo,
            XaiverDancerAction.SaberDance, XaiverDancerAction.TechnicalStep, XaiverDancerAction.FanDance,
            XaiverDancerAction.FanDanceII });
        var plan = XaiverRangedRotation.EvaluateDancer(input.InCombat, input.HasTarget, input.Area,
            input.GcdReady, input.CanWeave, input.Burst, esprit, 2, false, XaiverDancerAction.None, ready);
        return new(plan.Gcd.ToString(), plan.OffGcd.ToString(), $"伶俐：{esprit}/100；幻扇 2/4，尚未進入舞步。");
    }

    private static XaiverRoleLabResult Tank(string job, XaiverRoleLabInput i)
    {
        var kind = job switch
        {
            "PLD" => XaiverTankJob.Paladin, "WAR" => XaiverTankJob.Warrior,
            "DRK" => XaiverTankJob.DarkKnight, _ => XaiverTankJob.Gunbreaker
        };
        var capacity = job == "GNB" ? 3 : 100;
        var gauge = Resource(i, capacity, job == "GNB" ? 2 : 50);
        var state = new XaiverTankCombatState(kind, i.InCombat, i.HasTarget, i.Area, i.GcdReady,
            i.CanWeave, i.Burst, gauge, capacity, 7000, 3000,
            FreeGaugeSpender: false, DarkArts: false, SelfMitigationNeeded: false, InfuriateAtCap: true);
        var p = XaiverTankRotation.Evaluate(state, Sample(i, job switch
        {
            "PLD" => new[] { T.SingleCombo, T.AreaCombo, T.HolySpirit, T.HolyCircle },
            "WAR" => new[] { T.SingleCombo, T.AreaCombo, T.BeastSingleSpender, T.BeastAreaSpender, T.InnerRelease, T.Infuriate },
            "DRK" => new[] { T.SingleCombo, T.AreaCombo, T.Bloodspiller, T.Quietus, T.Edge, T.Flood },
            _ => new[] { T.SingleCombo, T.AreaCombo, T.BurstStrike, T.FatedCircle, T.GnashingFang, T.DoubleDown, T.NoMercy },
        }));
        return new(p.Gcd.ToString(), p.OffGcd.ToString(), $"量譜：{gauge}/{capacity}；MP 7000、保留 3000；未要求減傷。");
    }

    private static XaiverRoleLabResult Healer(string job, XaiverRoleLabInput i)
    {
        var resource = Resource(i, 3, 2);
        var party = i.HealingNeeded ? new double[] { 52, 83, 95, 100 } : new double[] { 97, 100, 100, 100 };
        var state = new XaiverHealerState(job, party, 70, resource, 7000, 3000, i.InCombat,
            i.HasTarget, i.Area, i.GcdReady, i.CanWeave, i.Burst, Addersting: 2);
        var p = XaiverHealerRotation.Evaluate(state, Sample(i, job switch
        {
            "WHM" => new[] { H.SingleDamage, H.AreaDamage, H.SingleHealingSpell, H.PartyHealingSpell, H.AfflatusSolace, H.AfflatusRapture, H.Tetragrammaton, H.PresenceOfMind },
            "SCH" => new[] { H.SingleDamage, H.AreaDamage, H.SingleHealingSpell, H.PartyHealingSpell, H.Lustrate, H.Indomitability, H.Aetherflow, H.ChainStratagem, H.EnergyDrain },
            "AST" => new[] { H.SingleDamage, H.AreaDamage, H.SingleHealingSpell, H.PartyHealingSpell, H.EssentialDignity, H.CelestialOpposition, H.Divination },
            _ => new[] { H.SingleDamage, H.AreaDamage, H.SingleHealingSpell, H.PartyHealingSpell, H.Druochole, H.Ixochole, H.Rhizomata, H.Toxikon, H.Phlegma },
        }));
        return new(p.Gcd.ToString(), p.OffGcd.ToString(), $"資源：{resource}/3；隊伍血量 {string.Join(", ", party)}%；治療門檻 70%。");
    }

    private static XaiverRoleLabResult Caster(string job, XaiverRoleLabInput i)
    {
        var state = new XaiverCasterState(i.InCombat, i.HasTarget, i.Area, i.GcdReady, i.CanWeave,
            i.Burst, Sample(i, job switch
            {
                "BLM" => new[] { C.SingleFiller, C.AreaFiller, C.FirePhaseSpell, C.Xenoglossy, C.Foul, C.Amplifier },
                "SMN" => new[] { C.SingleFiller, C.AreaFiller, C.ElementalSpell, C.EnergyDrain, C.EnergySiphon, C.Fester, C.Painflare },
                "RDM" => new[] { C.SingleFiller, C.AreaFiller, C.MeleeStarter, C.AreaMeleeStarter, C.Embolden },
                _ => new[] { C.SingleFiller, C.AreaFiller, C.HolyInWhite, C.SubtractivePalette, C.StarryMuse },
            }));
        var resource = job switch
        {
            "BLM" => Resource(i, 3, 3), "SMN" => Resource(i, 2, 2),
            "RDM" => Resource(i, 100, 50), _ => Resource(i, 100, 50)
        };
        var p = job switch
        {
            "BLM" => XaiverCasterRotation.EvaluateBlackMage(state, resource, 3, astralFire: true),
            "SMN" => XaiverCasterRotation.EvaluateSummoner(state, resource),
            "RDM" => XaiverCasterRotation.EvaluateRedMage(state, resource, 50, 0),
            _ => XaiverCasterRotation.EvaluatePictomancer(state, resource, 5, blackPaint: false, monochrome: false, freeSubtractivePalette:false)
        };
        var detail = job switch
        {
            "BLM" => $"通曉：{resource}/3；星極火狀態。",
            "SMN" => $"以太超流：{resource}/2.",
            "RDM" => $"白魔元 {resource}, 黑魔元 50；尚無近戰連擊層數。",
            _ => $"調色板：{resource}/100；5 層白漆，無單色效果。"
        };
        return new(p.Gcd.ToString(), p.OffGcd.ToString(), detail);
    }

    private static XaiverRoleLabResult Melee(string job, XaiverRoleLabInput i)
    {
        var kind = job switch
        {
            "MNK" => XaiverMeleeJob.Monk, "DRG" => XaiverMeleeJob.Dragoon,
            "NIN" => XaiverMeleeJob.Ninja, "SAM" => XaiverMeleeJob.Samurai,
            "RPR" => XaiverMeleeJob.Reaper, _ => XaiverMeleeJob.Viper
        };
        var cap = job is "MNK" ? 10 : job is "DRG" ? 0 : 100;
        var resource = Resource(i, cap, job is "MNK" ? 5 : job is "DRG" ? 0 : 90);
        var state = new XaiverMeleeState(kind, i.InCombat, i.HasTarget, i.Area, i.GcdReady, i.CanWeave,
            i.Burst, resource, Sample(i, job switch
            {
                "MNK" => new[] { M.SingleCombo, M.AreaCombo, M.SingleChakra, M.AreaChakra },
                "DRG" => new[] { M.SingleCombo, M.AreaCombo, M.Stardiver, M.Nastrond },
                "NIN" => new[] { M.SingleCombo, M.AreaCombo, M.SingleNinki, M.AreaNinki, M.Bunshin },
                "SAM" => new[] { M.SingleCombo, M.AreaCombo, M.Shinten, M.Kyuten, M.Iaijutsu },
                "RPR" => new[] { M.SingleCombo, M.AreaCombo, M.BloodStalk, M.GrimSwathe, M.Enshroud },
                _ => new[] { M.SingleCombo, M.AreaCombo, M.Reawaken, M.SerpentsIre },
            }),
            SecondaryResource:job == "RPR" ? 50 : 0, LifeOfTheDragon: job == "DRG");
        var p = XaiverMeleeRotation.Evaluate(state);
        var detail = job == "DRG" ? "紅龍血狀態中。" : $"主要資源：{resource}/{cap}" +
            (job == "RPR" ? "；夜遊魂：50/100。" : ".");
        return new(p.Gcd.ToString(), p.OffGcd.ToString(), detail);
    }

    private static int Resource(XaiverRoleLabInput i, int max, int fallback)
    {
        var value = i.ResourceOverride == -1 ? fallback : i.ResourceOverride;
        if (value < 0 || value > max)
            throw new ArgumentOutOfRangeException(nameof(i), $"Resource for this scenario must be between 0 and {max}.");
        return value;
    }

    private static HashSet<T> Sample<T>(XaiverRoleLabInput i, T[] ready) where T : struct, Enum =>
        i.SampleReadiness ? new(ready) : [];
}

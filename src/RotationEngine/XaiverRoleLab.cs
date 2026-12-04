using T = PromeRotation.Rebuilt.Engine.XaiverTankIntent;
using H = PromeRotation.Rebuilt.Engine.XaiverHealerIntent;
using C = PromeRotation.Rebuilt.Engine.XaiverCasterIntent;
using M = PromeRotation.Rebuilt.Engine.XaiverMeleeIntent;

namespace PromeRotation.Rebuilt.Engine;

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
        new(19, "PLD", "Tank", XaiverJobCapability.Offline),
        new(21, "WAR", "Tank", XaiverJobCapability.Offline),
        new(32, "DRK", "Tank", XaiverJobCapability.Offline),
        new(37, "GNB", "Tank", XaiverJobCapability.Offline),
        new(24, "WHM", "Healer", XaiverJobCapability.Offline),
        new(28, "SCH", "Healer", XaiverJobCapability.Offline),
        new(33, "AST", "Healer", XaiverJobCapability.Offline),
        new(40, "SGE", "Healer", XaiverJobCapability.Offline),
        new(20, "MNK", "Melee", XaiverJobCapability.Offline),
        new(22, "DRG", "Melee", XaiverJobCapability.Offline),
        new(30, "NIN", "Melee", XaiverJobCapability.Offline),
        new(34, "SAM", "Melee", XaiverJobCapability.Offline),
        new(39, "RPR", "Melee", XaiverJobCapability.Offline),
        new(41, "VPR", "Melee", XaiverJobCapability.Offline),
        new(23, "BRD", "Physical ranged", XaiverJobCapability.ReadOnly),
        new(31, "MCH", "Physical ranged", XaiverJobCapability.ManualStart),
        new(38, "DNC", "Physical ranged", XaiverJobCapability.ReadOnly),
        new(25, "BLM", "Caster", XaiverJobCapability.Offline),
        new(27, "SMN", "Caster", XaiverJobCapability.Offline),
        new(35, "RDM", "Caster", XaiverJobCapability.Offline),
        new(42, "PCT", "Caster", XaiverJobCapability.Offline),
    ]);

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
            _ => throw new ArgumentOutOfRangeException(nameof(jobRow), "Select an offline role fixture.")
        };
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
        return new(p.Gcd.ToString(), p.OffGcd.ToString(), $"Gauge: {gauge}/{capacity}; MP 7000, reserve 3000; mitigation not requested.");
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
        return new(p.Gcd.ToString(), p.OffGcd.ToString(), $"Resource: {resource}/3; party HP {string.Join(", ", party)}%; healing threshold 70%.");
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
            _ => XaiverCasterRotation.EvaluatePictomancer(state, resource, 5, blackPaint: false, monochrome: false, freeSubtractivePalette: false)
        };
        var detail = job switch
        {
            "BLM" => $"Polyglot: {resource}/3; Astral Fire.",
            "SMN" => $"Aetherflow: {resource}/2.",
            "RDM" => $"White Mana {resource}, Black Mana 50; no melee stacks.",
            _ => $"Palette: {resource}/100; 5 White Paint, no Monochrome."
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
            SecondaryResource: job == "RPR" ? 50 : 0, LifeOfTheDragon: job == "DRG");
        var p = XaiverMeleeRotation.Evaluate(state);
        var detail = job == "DRG" ? "Life of the Dragon: active." : $"Primary resource: {resource}/{cap}" +
            (job == "RPR" ? "; Shroud: 50/100." : ".");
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

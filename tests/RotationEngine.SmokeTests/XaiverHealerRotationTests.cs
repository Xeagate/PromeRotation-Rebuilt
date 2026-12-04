using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverHealerRotationTests
{
    public static void Run()
    {
        var state = new XaiverHealerState("WHM", [45, 100, 0], 60, 1, 5000, 3000,
            true, true, false, true, true, true);
        var ready = new HashSet<XaiverHealerIntent>(Enum.GetValues<XaiverHealerIntent>());
        AssertPlan(state, XaiverHealerIntent.None, XaiverHealerIntent.Tetragrammaton);
        AssertPlan(state with { CanWeave = false }, XaiverHealerIntent.AfflatusSolace, XaiverHealerIntent.None);
        AssertPlan(state with { CanWeave = false, PartyHealth = [45, 55] }, XaiverHealerIntent.AfflatusRapture, XaiverHealerIntent.None);
        AssertPlan(state with { CanWeave = false, Resource = 0 }, XaiverHealerIntent.SingleHealingSpell, XaiverHealerIntent.None);
        AssertPlan(state with { PartyHealth = [100, 0] }, XaiverHealerIntent.AfflatusMisery, XaiverHealerIntent.PresenceOfMind);

        var scholar = state with { Job = "SCH", PartyHealth = [40, 45] };
        AssertPlan(scholar, XaiverHealerIntent.None, XaiverHealerIntent.Indomitability);
        AssertPlan(scholar with { Resource = 0 }, XaiverHealerIntent.PartyHealingSpell, XaiverHealerIntent.None);
        AssertPlan(scholar with { Resource = 0, PartyHealth = [100] }, XaiverHealerIntent.SingleDamage, XaiverHealerIntent.Aetherflow);
        AssertPlan(scholar with { Resource = 3, PartyHealth = [100], BurstWindow = false }, XaiverHealerIntent.SingleDamage, XaiverHealerIntent.EnergyDrain);

        var astrologian = state with { Job = "AST", HasEnemy = false };
        AssertPlan(astrologian, XaiverHealerIntent.None, XaiverHealerIntent.EssentialDignity);
        AssertPlan(astrologian with { PartyHealth = [40, 45] }, XaiverHealerIntent.None, XaiverHealerIntent.CelestialOpposition);
        AssertPlan(astrologian with { PartyHealth = [100], HasEnemy = true, AreaDamageMode = true },
            XaiverHealerIntent.AreaDamage, XaiverHealerIntent.Divination);

        var sage = state with { Job = "SGE" };
        AssertPlan(sage, XaiverHealerIntent.None, XaiverHealerIntent.Druochole);
        AssertPlan(sage with { PartyHealth = [40, 45] }, XaiverHealerIntent.None, XaiverHealerIntent.Ixochole);
        AssertPlan(sage with { PartyHealth = [100], Resource = 0 }, XaiverHealerIntent.Phlegma, XaiverHealerIntent.Rhizomata);
        AssertPlan(sage with { PartyHealth = [100], Mp = 2999, Addersting = 1 }, XaiverHealerIntent.Toxikon, XaiverHealerIntent.None);
        AssertPlan(sage with { PartyHealth = [100], Mp = 2999 }, XaiverHealerIntent.None, XaiverHealerIntent.None);
        AssertPlan(sage with { GcdReady = false, CanWeave = false }, XaiverHealerIntent.None, XaiverHealerIntent.None);
        AssertPlan(sage with { PartyHealth = [0, 0] }, XaiverHealerIntent.None, XaiverHealerIntent.None);

        ready.Remove(XaiverHealerIntent.Indomitability);
        AssertPlan(scholar, XaiverHealerIntent.PartyHealingSpell, XaiverHealerIntent.None);

        void AssertPlan(XaiverHealerState snapshot, XaiverHealerIntent gcd, XaiverHealerIntent offGcd)
        {
            if (XaiverHealerRotation.Evaluate(snapshot, ready) != new XaiverHealerPlan(gcd, offGcd))
                throw new Exception($"Unexpected healer plan for {snapshot.Job}.");
        }
    }
}

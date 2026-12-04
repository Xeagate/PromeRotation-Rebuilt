import unittest
from pathlib import Path


PLUGIN = Path(__file__).resolve().parents[2] / "src" / "DalamudPlugin"


class TankHealerBurstWiringTests(unittest.TestCase):
    def test_medica_refresh_checks_nearby_injured_party_coverage(self):
        source = (PLUGIN / "HealerAutoRotation.cs").read_text(encoding="utf-8")
        coverage = source[source.index("private static bool NeedsMedicaCoverage"):source.index("public unsafe void Update")]
        self.assertIn("Plugin.PartyList[i]?.GameObject is IPlayerCharacter ally && IsUncovered(ally)", coverage)
        self.assertIn("distance <= 20", coverage)
        self.assertIn("!ally.StatusList.Any(s => s.SourceId == actor.EntityId", coverage)
        self.assertIn("(s.StatusId is 150 or 3880)", coverage)
        self.assertIn('NeedsMedicaCoverage(actor) ? Center("Medica II","Medica III")', source)

    def test_tank_followups_follow_observed_procs_and_native_adjustments(self):
        source = (PLUGIN / "TankAutoRotation.cs").read_text(encoding="utf-8")
        self.assertIn("Own(BladeOfHonorReadyStatus)", source)
        self.assertIn('honor.Name == "Blade of Honor" ? honor : default', source)
        self.assertLess(source.index('chain.Name is "Savage Claw" or "Wicked Talon"'),
                        source.index("Remaining(ReadyToReignStatus)"))
        self.assertIn('reignChain.Name is "Noble Blood" or "Lion Heart"', source)
        self.assertIn("Remaining(ReadyToBreakStatus)", source)

    def test_tank_burst_setup_and_temporary_ammo_use_live_state(self):
        source = (PLUGIN / "TankAutoRotation.cs").read_text(encoding="utf-8")
        self.assertIn('MayUseGoringBlade(area, Remaining(GoringBladeReadyStatus)', source)
        self.assertIn('MayStartWarriorBurst(canEstablishTempest, tempest > 0)', source)
        self.assertIn('ShouldApplyDarkside(darkside, mp, darkArts, DefensiveMpReserve)', source)
        self.assertLess(source.index('Ready("Living Shadow", Self)'), source.index('Ready("Blood Weapon", Self, "Delirium")'))
        self.assertIn('var bloodfest = Own(BloodfestStatus);', source)
        self.assertIn('LiveCartridgeCapacity(actor.Level, gauge, bloodfest)', source)
        self.assertIn('MayUseBloodfest(actor.Level, gauge, bloodfest)', source)
        self.assertIn('? Ready("Bloodfest", singleTarget) : default;', source)

    def test_paladin_tracks_observed_buff_and_preserves_disabled_fallback(self):
        source = (PLUGIN / "TankAutoRotation.cs").read_text(encoding="utf-8")
        self.assertIn('fightOrFlight != 0 && Plugin.AllowsSkill(fightOrFlight)', source)
        self.assertIn(
            '!alignMagicBurst || Own(FightOrFlightStatus) ? Ready("Requiescat", singleTarget, "Imperator")',
            source,
        )

    def test_dark_knight_requires_scorn_and_gcd(self):
        source = (PLUGIN / "TankAutoRotation.cs").read_text(encoding="utf-8")
        self.assertIn('gcd && Own(ScornStatus) && Submit(m, Ready("Disesteem", singleTarget))', source)

    def test_scholar_burst_respects_heal_priority_and_applied_status(self):
        source = (PLUGIN / "HealerAutoRotation.cs").read_text(encoding="utf-8")
        self.assertLess(source.index("if (need.Target != 0)"), source.index("28 => ChooseScholarDamageWeave()"))
        self.assertIn("s.StatusId == ImpactImminentStatus && Active(s.RemainingTime)", source)
        self.assertIn('awaitingImpact ? Enemy("Baneful Impaction")', source)
        self.assertIn('!alreadyChained ? Enemy("Chain Stratagem")', source)
        self.assertIn('flow > 1 ? Enemy("Energy Drain")', source)

    def test_healer_dots_only_in_single_target_damage_gcd_branch(self):
        source = (PLUGIN / "HealerAutoRotation.cs").read_text(encoding="utf-8")
        damage = source[source.index("else if (gcd)"):source.index("action = First(actor.CurrentMp")]
        for family in ("WhiteMageDots", "ScholarDots", "AstrologianDots"):
            self.assertIn(f"MaintainDot({family},", damage)
        self.assertIn("if (area || !canDamage || enemy.MaxHp == 0", source)
        self.assertIn("s.SourceId == actor.EntityId && Array.IndexOf(statuses, s.StatusId) >= 0", source)
        self.assertIn("!float.IsFinite(s.RemainingTime) || s.RemainingTime > 2.5f", source)
        self.assertIn("return Enemy(root, upgrades)", source)

import unittest
from pathlib import Path


SOURCE = (Path(__file__).resolve().parents[2] / "src" / "DalamudPlugin" /
          "HealerAutoRotation.cs").read_text(encoding="utf-8")


class HealerRotationAvailabilityTests(unittest.TestCase):
    def test_white_mage_assize_not_limited_to_holy_radius(self):
        self.assertIn('Center("Presence of Mind"), distance <= 20 ? Center("Assize")', SOURCE)

    def test_scholar_reserves_last_drain_but_still_refills(self):
        self.assertIn('flow <= 1 ? Center("Aetherflow")', SOURCE)
        self.assertIn('flow > 1 ? Enemy("Energy Drain")', SOURCE)

    def test_astrologian_fallback_uses_existing_triage_recipient(self):
        start = SOURCE.index("Spell ChooseAstrologian(ulong t, bool group)")
        section = SOURCE[start:SOURCE.index("Spell ChooseSageDamage()", start)]
        self.assertLess(section.index('Ready("Essential Dignity",t)'), section.index('Ready("Celestial Intersection",t)'))

    def test_sage_can_weave_psyche_when_rhizomata_is_unavailable(self):
        self.assertIn('40 => First(Plugin.JobGauges.Get<SGEGauge>().Addersgall == 0 ? Center("Rhizomata") : default,\n'
                      '                    Enemy("Psyche"))', SOURCE)
        self.assertLess(SOURCE.index("if (need.Target != 0)"), SOURCE.index('Enemy("Psyche")'))

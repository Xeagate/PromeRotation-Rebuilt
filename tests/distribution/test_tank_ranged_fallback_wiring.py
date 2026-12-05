import unittest
from pathlib import Path


SOURCE = (Path(__file__).resolve().parents[2] / "src/DalamudPlugin/PvE/TankAutoRotation.cs").read_text(encoding="utf-8")


class TankRangedFallbackWiringTests(unittest.TestCase):
    def test_dark_knight_area_mode_does_not_rebuild_melee_outside_anchor_range(self):
        drk = SOURCE[SOURCE.index("case XaiverTankJob.DarkKnight:"):SOURCE.index("case XaiverTankJob.Gunbreaker:")]
        fallback = SOURCE[SOURCE.index("if (gauge < 0 || gauge > capacity)"):SOURCE.index("if (single.IsValid) choices")]
        self.assertIn('single = Ready("Unmend", singleTarget)', drk)
        self.assertIn('group = near ? (Prior("Unleash")', drk)
        self.assertIn("if (near && !single.IsValid)", fallback)
        self.assertIn("if (near && !group.IsValid)", fallback)

import unittest
from pathlib import Path

SOURCE = (Path(__file__).resolve().parents[2] / "src/DalamudPlugin/PvE/MachinistAutoRotation.cs").read_text()


class MachinistAreaSampleTests(unittest.TestCase):
    def test_engaged_cone_drives_native_area_choices_without_switching_target(self):
        self.assertIn("CountAreaTargets(player, target)", SOURCE)
        self.assertIn("XaiverMachinistAreaPolicy.IsInSampleCone(forward,", SOURCE)
        self.assertIn("XaiverTargetSelector.CanContinueAuto(actor, enemy)", SOURCE)
        self.assertIn("PreferAreaFiller(UseAreaTools, level)", SOURCE)
        self.assertIn("var preferArea = UseAreaOverheat(level);", SOURCE)
        self.assertIn("CanApplyBioblaster(UseAreaTools, level,", SOURCE)
        self.assertNotIn("TargetManager.Target =", SOURCE)

    def test_tool_guard_covers_the_synced_hot_shot_rank(self):
        self.assertIn('var anchorName = level >= 76 ? "Air Anchor" : "Hot Shot";', SOURCE)
        self.assertIn('ResolveAction(manager, "Hot Shot", "Air Anchor", airRow)', SOURCE)

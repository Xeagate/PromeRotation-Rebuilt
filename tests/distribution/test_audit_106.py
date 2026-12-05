from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[2]
PLUGIN = ROOT / "src/DalamudPlugin"

class Audit106(unittest.TestCase):
    def test_transforms_have_independent_skill_switches(self):
        panel = (PLUGIN / "XaiverSkillPanel.cs").read_text()
        self.assertIn("IsRotationTransformation(job.Row, a)", panel)
        self.assertIn("XaiverNinjaTenChiJin.VerifyVariant", panel)
        self.assertIn("XaiverTankActionRows.IsKnownTransformation", panel)
        self.assertIn("XaiverCasterActionBindings.MatchesMorph", panel)
        self.assertIn("XaiverMeleeActionRows.NativeException", panel)

    def test_timeline_arming_and_wipe_preserve_area(self):
        window = (PLUGIN / "ActionTimelineWindow.cs").read_text()
        executor = (PLUGIN / "XaiverTimelineExecutor.cs").read_text()
        self.assertIn("rotation.IsEnabled ? rotation.AreaMode : Plugin.DefaultAreaFor(", window)
        self.assertIn("suspendedWipeMode?.Area ?? area", executor)
        self.assertIn("rotation.Start(areaMode: next.AreaMode", executor)

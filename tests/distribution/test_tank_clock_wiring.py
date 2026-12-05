"""Keep cooldown observations independent from which skills are permitted to cast."""
from pathlib import Path
import unittest

PLUGIN = Path(__file__).resolve().parents[2] / "src" / "DalamudPlugin"


class TankClockWiring(unittest.TestCase):
    def test_timing_does_not_use_submission_gate(self):
        source = (PLUGIN / "PvE/TankAutoRotation.cs").read_text(encoding="utf-8")
        timing = source.split("public unsafe void Update", 1)[1].split("var singleTarget", 1)[0]
        self.assertIn("rows.TryGetValue(first, out var gcdReference)", timing)
        for name in ("IsRecastTimerActive", "GetRecastTime", "GetRecastTimeElapsed"):
            self.assertIn(f"{name}(ActionType.Action, gcdReference)", timing)
        self.assertNotIn("Resolve(m, first", timing)
        self.assertNotIn("Plugin.AllowsSkill", timing)
        self.assertIn("Plugin.AllowsSkill(baseId, adjusted)", source)
        self.assertIn("Plugin.AllowsSkill(action.Id)", source)


if __name__ == "__main__":
    unittest.main()

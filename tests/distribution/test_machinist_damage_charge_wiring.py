from pathlib import Path
import unittest


class MachinistDamageChargeWiring(unittest.TestCase):
    def test_upgrades_are_verified_and_both_eligibility_paths_keep_native_checks(self):
        source = (Path(__file__).parents[2] / "src/DalamudPlugin/PvE/MachinistAutoRotation.cs").read_text()
        self.assertIn("private const uint DoubleCheckRow = 36979;", source)
        self.assertIn("private const uint CheckmateRow = 36980;", source)
        self.assertIn('DoubleCheckRow => "Double Check"', source)
        self.assertIn('CheckmateRow => "Checkmate"', source)
        self.assertIn("sameGroup ? (int)manager->GetCurrentCharges(baseAction) : 0", source)
        self.assertIn("GetActionStatus(ActionType.Action, action, targetId) == 0", source)
        self.assertIn("observed > 0 && manager->GetActionStatus(ActionType.Action, action, targetId, false) == 0", source)
        self.assertIn("!manager->UseAction(ActionType.Action, action, target)", source)

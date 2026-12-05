from pathlib import Path
import unittest

class MachinistSawWiring(unittest.TestCase):
    def test_explicit_native_chain_and_proc(self):
        text = (Path(__file__).parents[2] / "src/DalamudPlugin/PvE/MachinistAutoRotation.cs").read_text()
        self.assertIn("private const uint ChainSawRow = 25788;", text)
        self.assertIn("private const uint ExcavatorRow = 36981;", text)
        self.assertIn("private const uint ExcavatorReadyStatus = 3865;", text)
        self.assertIn("ReadOwnStatus(player, player.EntityId, ExcavatorReadyStatus)", text)
        self.assertIn("!Plugin.AllowsSkill(ChainSawRow, row)", text)
        self.assertIn("GetActionStatus(ActionType.Action, row, targetId) != 0", text)
        self.assertNotIn('TryUse(manager, "Chain Saw", "Excavator"', text)

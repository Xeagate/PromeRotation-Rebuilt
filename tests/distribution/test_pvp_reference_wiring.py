import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2] / "src/DalamudPlugin"


class PvpReferenceWiring(unittest.TestCase):
    def test_reference_tab_only_reads_the_pvp_action_sheet(self):
        panel = (ROOT / "XaiverPvpPanel.cs").read_text(encoding="utf-8")
        menu = (ROOT / "StatusWindow.cs").read_text(encoding="utf-8")
        self.assertIn('("PvP 職業參考",', menu)
        self.assertIn("case 8: pvpPanel.Draw();", menu)
        self.assertIn("a.IsPvP, a.IsPlayerAction, a.ClassJob.RowId", panel)
        for operation in ("UseAction", "ActionManager", "TargetManager", "CombatAutoRotation", "TrainingHint"):
            self.assertNotIn(operation, panel)
        self.assertIn("Plugin.ClientState.IsPvP", (ROOT / "CombatAutoRotation.cs").read_text())

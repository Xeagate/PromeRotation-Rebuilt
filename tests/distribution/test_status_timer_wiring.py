from pathlib import Path
import unittest


class StatusTimerWiring(unittest.TestCase):
    def test_uses_game_metadata_and_not_the_company_refresh_timer(self):
        src = (Path(__file__).parents[2] / "src/DalamudPlugin/XaiverGameStatusPanel.cs").read_text()
        self.assertIn("companyAction = hasRow && row.IsFcBuff", src)
        self.assertIn("XaiverStatusDuration.Format(status.RemainingTime, companyAction, hasRow && row.IsPermanent)", src)
        self.assertNotIn('status.RemainingTime:F1', src)

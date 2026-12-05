from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[2] / "src"


class TimelineInspectionWiring(unittest.TestCase):
    def test_preview_is_read_only_and_journal_observes_existing_execution(self):
        window = (ROOT / "DalamudPlugin/ActionTimelineWindow.cs").read_text(encoding="utf-8")
        preview = window.split("private void DrawOfflinePreview()", 1)[1].split("private void DrawExecutionJournal()", 1)[0]
        self.assertIn("XaiverOpenerPreview.Build(plan.OpenerActions", preview)
        for forbidden in ("UseAction", "ActionManager", "Plugin.", ".Arm(", "rotation.Start"):
            self.assertNotIn(forbidden, preview)
        engine = (ROOT / "RotationEngine/XaiverTimelinePlayback.cs").read_text(encoding="utf-8")
        self.assertIn("Plan.Evaluate(Elapsed, casts, Journal.Record)", engine)
        executor = (ROOT / "DalamudPlugin/XaiverTimelineExecutor.cs").read_text(encoding="utf-8")
        line = executor.index("XaiverTimelineJournalState.Accepted")
        self.assertLess(executor.index("if (Submit(player, target, action, fighting, countdown))"), line)
        self.assertIn("逾時略過", window)

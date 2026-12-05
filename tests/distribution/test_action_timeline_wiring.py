import unittest
from pathlib import Path


PLUGIN = Path(__file__).resolve().parents[2] / "src/DalamudPlugin"


class ActionTimelineWiringTests(unittest.TestCase):
    def test_timeline_has_read_only_entry_points_and_observes_combat_before_solver(self):
        plugin = (PLUGIN / "Plugin.cs").read_text(encoding="utf-8")
        settings = (PLUGIN / "SettingsWindow.cs").read_text(encoding="utf-8")
        window = (PLUGIN / "ActionTimelineWindow.cs").read_text(encoding="utf-8")
        hook = plugin.split("Trace { get; } = new(onAccepted:", 1)[1].split("public Configuration", 1)[0]
        self.assertIn("Timeline.RecordAccepted(entry);", hook)
        self.assertIn("windowSystem.AddWindow(actionTimeline)", plugin)
        self.assertIn('case "timeline":', plugin)
        self.assertIn('ImGui.Button("開啟戰鬥時間軸")', settings)
        update = plugin.split("private void OnFrameworkUpdate", 1)[1]
        self.assertLess(update.index("Timeline.ObserveCombat"), update.index("if (!autoRotation.IsEnabled)"))
        self.assertIn("ClientState.IsLoggedIn && !ClientState.IsPvP", update)
        self.assertIn("不等於已命中", window)
        self.assertNotIn("UseAction", window)

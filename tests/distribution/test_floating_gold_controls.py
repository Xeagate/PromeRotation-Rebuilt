from pathlib import Path
import unittest


class FloatingGoldControls(unittest.TestCase):
    def test_runtime_version_and_mode_controls(self):
        src = (Path(__file__).parents[2] / "src/DalamudPlugin/FloatingControlWindow.cs").read_text()
        self.assertIn("typeof(Plugin).Assembly.GetName().Version", src)
        self.assertIn("startRotation(mode == XaiverFloatingMode.Auto)", src)
        self.assertIn("rotation.Stop()", src)
        self.assertNotIn("v0.8.2a2", src)

    def test_position_lock_guards_both_drag_and_resize(self):
        src = (Path(__file__).parents[2] / "src/DalamudPlugin/FloatingControlWindow.cs").read_text()
        self.assertIn("!configuration.FloatingControlLocked && ImGui.IsItemActive()", src)
        self.assertIn("Flags |= ImGuiWindowFlags.NoResize", src)
        self.assertIn("Flags &= ~ImGuiWindowFlags.NoResize", src)
        self.assertIn("configuration.FloatingControlLocked = !configuration.FloatingControlLocked;", src)

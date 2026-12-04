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
        self.assertIn("drag.Update(ImGui.GetMousePos(), ImGui.IsMouseDown(ImGuiMouseButton.Left), locked)", src)
        self.assertIn("drag.Begin(ImGui.GetMousePos(), ImGui.GetWindowPos(), configuration.FloatingControlLocked)", src)
        self.assertIn("lockedFlags = ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize", src)
        self.assertIn("Flags |= lockedFlags", src)
        self.assertIn("Flags &= ~lockedFlags", src)
        self.assertIn("configuration.FloatingControlLocked = !configuration.FloatingControlLocked;", src)

    def test_liquid_optics_cover_both_rows_with_fallback(self):
        src = (Path(__file__).parents[2] / "src/DalamudPlugin/FloatingControlWindow.cs").read_text()
        self.assertIn("glasswork.Glass.DrawWindowBackground(in shell", src)
        self.assertIn("glasswork.Glass.TryDraw(draw, shapes[..count], in glass)", src)
        self.assertIn("glasswork.Glass.TryDraw(draw, in rail, in glass)", src)
        self.assertIn("DrawFrame(layout, glasswork.Glass.CanRecord())", src)

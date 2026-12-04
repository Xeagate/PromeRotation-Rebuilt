from pathlib import Path
import unittest


class FloatingGoldControls(unittest.TestCase):
    def test_runtime_version_and_mode_controls(self):
        src = (Path(__file__).parents[2] / "src/DalamudPlugin/FloatingControlWindow.cs").read_text()
        self.assertIn("typeof(Plugin).Assembly.GetName().Version", src)
        self.assertIn("startRotation(mode == XaiverFloatingMode.Auto)", src)
        self.assertIn("rotation.Stop()", src)
        self.assertIn("var selected = rotation.SelectedMode;", src)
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


    def test_compact_row_keeps_expand_and_lock_beside_icon_and_modes(self):
        src = (Path(__file__).parents[2] / "src/DalamudPlugin/FloatingControlWindow.cs").read_text()
        row = src.split("private void DrawCompactRow(", 1)[1].split("private bool DrawCompactIcon(", 1)[0]
        compact = src.split("private bool DrawCompactIcon(", 1)[1].split("private void DrawExpandedHeader(", 1)[0]
        self.assertLess(row.index("DrawCompactIcon("), row.index("DrawModes("))
        self.assertLess(row.index("DrawModes("), row.index("DrawCollapseToggle(layout, headerGlass, collapsed: true)"))
        self.assertLess(row.index("DrawCollapseToggle("), row.index("DrawLockToggle("))
        self.assertNotIn('Pill("設定##Settings"', row)
        self.assertIn('Pill("##CompactExpand"', compact)
        self.assertIn("SetCollapsed(false, layout)", compact)
        self.assertIn("drag.WasDragged", compact)
        self.assertNotIn("VersionLabel", compact)
        self.assertNotIn('Pill("設定##Settings"', compact)
        self.assertIn("var railTop = collapsed ? top", src)


    def test_smaller_utility_glyphs_keep_independent_click_regions(self):
        src = (Path(__file__).parents[2] / "src/DalamudPlugin/FloatingControlWindow.cs").read_text()
        self.assertIn('Pill("##CollapseToggle", layout.ActionWidth, layout.HeaderHeight', src)
        self.assertIn('Pill("##FloatingLock", layout.ActionWidth, layout.HeaderHeight', src)
        self.assertIn("5 * layout.CompactUtilityGlyphScale", src)
        self.assertIn("DrawLock(lockCenter, layout.CompactUtilityGlyphScale,", src)
        self.assertIn("layout.ContentTopInset(ImGui.GetWindowSize().Y)", src)

    def test_expanded_panel_labels_current_mode_and_has_three_joined_commands(self):
        src = (Path(__file__).parents[2] / "src/DalamudPlugin/FloatingControlWindow.cs").read_text()
        header = src.split("private void DrawExpandedHeader(", 1)[1].split("private void DrawCommandGroup(", 1)[0]
        commands = src.split("private void DrawCommandGroup(", 1)[1].split("private static void DrawGear(", 1)[0]
        self.assertIn("DrawLeft(Title,", header)
        self.assertIn('var modeText = "目前：" + mode;', header)
        self.assertIn("DrawCommandGroup(layout, glass, command)", header)
        self.assertIn("3 * commandWidth", commands)
        self.assertIn("if (clicked) openSettings();", commands)
        self.assertIn("if (clicked) SetCollapsed(true, layout);", commands)
        self.assertIn("if (clicked) hide();", commands)

    def test_original_glass_chrome_does_not_depend_on_button_arrangement(self):
        src = (Path(__file__).parents[2] / "src/DalamudPlugin/FloatingControlWindow.cs").read_text()
        self.assertIn("AppearanceCatalog.FamilyOf(glasswork.Look.Name) == AppearanceCatalog.Amethyst", src)
        self.assertIn("DrawWindowBackground(in shell, 24 * layout.Scale)", src)
        self.assertIn("Outline(start + new Vector2(7 * scale)", src)
        self.assertEqual(src.count("private void Ornament("), 1)
        self.assertEqual(src.count("Ornament(new Vector2(middle,"), 2)
        self.assertIn("new Vector2(railWidth, layout.RailHeight), layout.RailHeight * .5f", src)
        self.assertIn("Palette(0xFFF388E9, glasswork.Look.Accent, .95f)", src)
        self.assertIn("var (brand, command) = layout.ExpandedHeader(width);", src)
        self.assertIn("cursor.X += brand + layout.Gap;", src)
        self.assertIn('ImGui.InvisibleButton("XaiverRotation##Move"', src)
        self.assertIn("var side = layout.ExpandedArtworkSide;", src)
        self.assertIn("ImGui.SetCursorPos(new Vector2(left, railTop));", src)
        self.assertIn("DrawModes(layout, railGlass, ImGui.GetContentRegionAvail().X, expanded: true)", src)

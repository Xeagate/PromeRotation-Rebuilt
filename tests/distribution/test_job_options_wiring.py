import unittest
from pathlib import Path

PLUGIN = Path(__file__).resolve().parents[2] / "src/DalamudPlugin"


class JobOptionsWiringTests(unittest.TestCase):
    def read(self, path):
        return (PLUGIN / path).read_text(encoding="utf-8")

    def test_pvp_and_offline_scope_not_changed_by_job_setting(self):
        status = self.read("StatusWindow.cs")
        self.assertIn('DrawJobTab("技能開關", () => skillPanel.Draw(configuration, autoRotation, job))', status)
        self.assertIn('DrawJobTab("離線模擬", () => DrawJobLab(pickJob: false))', status)
        self.assertIn("Plugin.ObjectTable.LocalPlayer?.ClassJob.RowId != job", status)
        self.assertIn("pvpPanel.Draw()", status)

    def test_job_overrides_have_live_consumers(self):
        plugin = self.read("Plugin.cs")
        self.assertIn("TargetPriorityFor(ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0)", plugin)
        self.assertIn("TrueNorthFor(ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0)", plugin)
        rotation = self.read("PvE/CombatAutoRotation.cs")
        self.assertIn("AutomaticTargeting ? Plugin.AutoTargetPriority : XaiverTargetPriority.Manual", rotation)
        self.assertIn("Plugin.UseTrueNorthForPositionals", self.read("PvE/MeleeAutoRotation.cs"))
        self.assertIn("StopForSkillChange(job, live, rotation);", self.read("XaiverSkillPanel.cs"))

    def test_settings_and_previous_entry_points_remain_available(self):
        plugin = self.read("Plugin.cs")
        for command in ('"toggle"', '"jobs"', '"options"', '"settings"'):
            self.assertIn(f"case {command}:", plugin)
        settings = self.read("SettingsWindow.cs")
        self.assertIn('DrawTab("通用", DrawGeneral)', settings)
        self.assertIn('DrawTab("自動與目標", DrawCombatOptions)', settings)
        self.assertIn("ChangeManualMacroQueue?.Invoke(macroQueue)", settings)

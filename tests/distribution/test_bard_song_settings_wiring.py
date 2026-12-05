import unittest
from pathlib import Path


PLUGIN = Path(__file__).resolve().parents[2] / "src/DalamudPlugin"


class BardSongSettingsWiringTests(unittest.TestCase):
    def test_each_duration_persists_and_reaches_automatic_rotation(self):
        settings = (PLUGIN / "SettingsWindow.cs").read_text(encoding="utf-8")
        configuration = (PLUGIN / "Configuration.cs").read_text(encoding="utf-8")
        preview = (PLUGIN / "PvE/RangedLivePreview.cs").read_text(encoding="utf-8")
        self.assertIn('DrawTab("詩人歌軸", DrawBardSongSettings)', settings)
        song_settings = settings.split("private void DrawBardSongSettings()", 1)[1].split("private void DrawGeneral()", 1)[0]
        for key in ("BardMinuetSeconds", "BardBalladSeconds", "BardPaeonSeconds"):
            self.assertIn(f"public int {key}", configuration)
            self.assertIn(f"configuration.{key} =", song_settings)
        self.assertIn("configuration.Save();", song_settings)
        self.assertIn("SongTransition(gauge.Song.ToString(), gauge.LastSong.ToString(), seconds, ready,", preview)
        self.assertIn("Plugin.BardSongDurations)", preview)

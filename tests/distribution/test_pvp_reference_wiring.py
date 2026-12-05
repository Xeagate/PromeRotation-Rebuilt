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

    def test_practice_is_separate_from_player_state_and_action_submission(self):
        panel = (ROOT / "XaiverPvpPanel.cs").read_text(encoding="utf-8")
        menu = (ROOT / "StatusWindow.cs").read_text(encoding="utf-8")
        self.assertIn('("PVE_AI",', menu)
        self.assertIn("case PveAiPage: DrawPracticeWorkspace(); break;", menu)
        self.assertIn("pveAi.SelectJob(labJob);", menu)
        workspace = menu.split("private void DrawPracticeWorkspace()", 1)[1].split("private void DrawJobLab(", 1)[0]
        self.assertIn("XaiverPracticeRules.Pve", workspace)
        self.assertIn("DrawJobLab(showPracticeLink: false)", workspace)
        self.assertIn("else pveAi.Draw()", workspace)
        self.assertNotIn("XaiverPvpPracticePanel", panel)
        self.assertIn("GetExcelSheet<GameAction>(ClientLanguage.English)", panel)
        practice = (ROOT / "XaiverPvpPracticePanel.cs").read_text(encoding="utf-8")
        self.assertIn("using System.Collections.Generic;", practice)
        self.assertIn('ImGui.Checkbox("啟用 PVE_AI 情境演練", ref enabled)', practice)
        self.assertIn("if (!enabled) return;", practice)
        self.assertNotIn("木人", practice)
        self.assertIn("CreatePvp(jobs[jobIndex].JobRow, XaiverPracticeRules.Pvp,", practice)
        model = (ROOT.parent / "RotationEngine/XaiverPvpPractice.cs").read_text(encoding="utf-8")
        for source in (practice, model):
            for operation in ("Plugin.", "UseAction", "ActionManager", "ObjectTable", "ClientState",
                              "TargetManager", "FFXIVClientStructs", "SendInput", "HttpClient"):
                self.assertNotIn(operation, source)
        self.assertIn("!inPvP", (ROOT.parent / "RotationEngine/XaiverAutoRun.cs").read_text())

    def test_practice_uses_verified_pvp_names(self):
        import re
        model = (ROOT.parent / "RotationEngine/XaiverPvpPractice.cs").read_text(encoding="utf-8")
        maps = (ROOT / "UiZhTw.OfficialActionNames.cs").read_text(encoding="utf-8")
        official = set(re.findall(r'\["([^"]+)"\]', maps.split("OfficialPvpActionNames", 1)[1]))
        rows = re.findall(r"\[(\d+)\] = Job\(([^\n]+)\)", model)
        self.assertEqual(len({row for row, _ in rows}), 21)
        lessons = set()
        for _, row in rows:
            labels = re.findall(r'"([^"]+)"', row)
            self.assertEqual(len(labels), 6)
            names, lesson = labels[:5], labels[-1]
            self.assertEqual(len(set(names)), 5)
            self.assertEqual(set(names) - official, set())
            lessons.add(lesson)
        self.assertEqual(len(lessons), 21)

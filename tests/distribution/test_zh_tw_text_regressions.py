"""Small regression tripwire for confirmed Simplified Chinese leaks, not a language detector."""
import json
import re
import subprocess
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
KNOWN_LEAKS = str.maketrans({"\u60ac": "懸", "\u8ba4": "認", "\u5bfc": "導", "\u6b8b": "殘"})


class TraditionalChineseStrings(unittest.TestCase):
    def test_confirmed_simplified_characters_do_not_return_to_tracked_utf8(self):
        names = subprocess.check_output(["git", "ls-files", "-z"], cwd=ROOT).decode().split("\0")
        findings = []
        for name in filter(None, names):
            path = ROOT / name
            try:
                source = path.read_text(encoding="utf-8")
            except UnicodeDecodeError:
                continue
            for number, line in enumerate(source.splitlines(), 1):
                if line.translate(KNOWN_LEAKS) != line:
                    findings.append(f"{name}:{number}")
        self.assertEqual(findings, [], "Use Traditional Chinese; encode a legacy input token separately.")


    def test_official_names_keep_pve_and_pvp_separate(self):
        source = (ROOT / "src/DalamudPlugin/UiZhTw.OfficialActionNames.cs").read_text(encoding="utf-8")
        pve, pvp = source.split("OfficialPvpActionNames", 1)
        for title, expected in (
            ("Double Check", "雙將"), ("Automaton Queen", "后型自走人偶"),
            ("Excavator", "掘地飛輪"), ("Blazing Shot", "烈焰彈"), ("Writhing Snap", "飛蛇之牙"),
            ("Fan Dance", "扇舞・序"),
        ):
            self.assertIn(f'["{title}"] = "{expected}"', pve)
        self.assertIn('["Fan Dance"] = "扇舞"', pvp)
        self.assertIn(r'["Shade Shift"] = "\u6B8B影"', pve)
        self.assertEqual(len(re.findall(r'^        \[', pve, flags=re.M)), 878)
        self.assertEqual(len(re.findall(r'^        \[', pvp, flags=re.M)), 316)
        for lane in (pve, pvp):
            keys = re.findall(r'^        \["([^"]+)"\]', lane, flags=re.M)
            self.assertEqual(len(keys), len({key.upper() for key in keys}))
            self.assertIn("new(StringComparer.OrdinalIgnoreCase)", lane)
        locale = (ROOT / "src/DalamudPlugin/UiZhTw.cs").read_text(encoding="utf-8")
        self.assertLess(locale.index("OfficialPveActionNames.TryGetValue"), locale.index("Labels.TryGetValue"))
        panel = (ROOT / "src/DalamudPlugin/PvP/XaiverPvpPanel.cs").read_text(encoding="utf-8")
        self.assertIn("UiZhTw.PvpLabel(a.Name.ToString())", panel)

    def test_bundled_opener_retains_numeric_ids(self):
        plan = json.loads((ROOT / "docs/examples/timeline/xaiver-mch-level100-auto-opener.json").read_text(encoding="utf-8"))
        self.assertEqual([row["actionId"] for row in plan["opener"]][:5], [16500, 16498, 25788, 36981, 36982])
        self.assertEqual(plan["opener"][3]["gcd"], "掘地飛輪")
        self.assertEqual(plan["opener"][3]["weaves"][0]["actionId"], 16501)
        self.assertIn("后型自走人偶", plan["opener"][3]["weaves"][0]["name"])

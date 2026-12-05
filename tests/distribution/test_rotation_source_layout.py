from pathlib import Path
import unittest
import re

ROOT = Path(__file__).resolve().parents[2] / "src"


class RotationSourceLayout(unittest.TestCase):
    def test_live_adapters_and_pvp_practice_have_distinct_folders(self):
        plugin = ROOT / "DalamudPlugin"
        engine = ROOT / "RotationEngine"
        expected_live = {"Caster", "Combat", "Healer", "Machinist", "Melee", "Ranged", "Tank"}
        self.assertEqual({p.name for p in (plugin / "PvE").glob("*AutoRotation.cs")},
                         {f"{role}AutoRotation.cs" for role in expected_live})
        self.assertFalse(list(plugin.glob("*AutoRotation.cs")))
        for name in ("XaiverPvpCatalog.cs", "XaiverPvpPractice.cs"):
            self.assertTrue((engine / "PvP" / name).is_file())
        for folder in (engine / "PvP", plugin / "PvP"):
            for path in folder.glob("*.cs"):
                self.assertNotRegex(path.read_text(encoding="utf-8-sig"), r"\b(UseAction|ActionManager)\b")


    def test_all_jobs_pair_pve_and_pvp_rules_in_the_same_directory(self):
        engine = ROOT / "RotationEngine"
        jobs = engine / "Jobs"
        catalog = (engine / "PvP/XaiverPvpCatalog.cs").read_text()
        codes = set(re.findall(r'Job\(\d+, "([A-Z]+)"', catalog))
        self.assertEqual(len(codes), 21)
        self.assertEqual(codes, {p.name for p in jobs.iterdir() if p.is_dir()})
        runner = (engine / "PvP/XaiverPvpPractice.cs").read_text()
        for code in codes:
            with self.subTest(job=code):
                self.assertTrue((jobs / code / "PvE.cs").is_file())
                pvp = (jobs / code / "PvP.cs").read_text()
                self.assertIn(f"Build{code}PvP()", pvp)
                self.assertIn(f"Build{code}PvP()", runner)
                self.assertNotRegex(pvp, r"\b(UseAction|ActionManager|ObjectTable|ClientState)\b")

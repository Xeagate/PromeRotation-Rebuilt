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


    def test_all_jobs_pair_pve_and_pvp_rules_in_the_same_file(self):
        engine = ROOT / "RotationEngine"
        jobs = engine / "Jobs"
        catalog = (engine / "PvP/XaiverPvpCatalog.cs").read_text()
        codes = set(re.findall(r'Job\(\d+, "([A-Z]+)"', catalog))
        self.assertEqual(len(codes), 21)
        self.assertEqual(codes, {p.name for p in jobs.iterdir() if p.is_dir()})
        runner = (engine / "XaiverRotationEngine.cs").read_text()
        offline = (engine / "PvP/XaiverPvpPractice.cs").read_text()
        self.assertIn("XaiverRotationEngine.FindOfflinePvp(job)", offline)
        for name in ("CombatAutoRotation", "CasterAutoRotation", "HealerAutoRotation", "MeleeAutoRotation",
                     "TankAutoRotation", "MachinistAutoRotation", "RangedLivePreview"):
            adapter = (ROOT / "DalamudPlugin/PvE" / f"{name}.cs").read_text()
            self.assertIn("XaiverRotationEngine.FindPve(", adapter, name)
            self.assertNotIn("FindOfflinePvp", adapter, name)
        for code in codes:
            with self.subTest(job=code):
                folder = jobs / code
                self.assertFalse((folder / "PvE.cs").exists() or (folder / "PvP.cs").exists())
                merged = (folder / "Rotation.cs").read_text()
                self.assertEqual(merged.count("#region PvE"), 1)
                self.assertEqual(merged.count("#region PvP Offline"), 1)
                pve, pvp = merged.split("#region PvP Offline", 1)
                self.assertIn(f"Build{code}Rotation()", pve)
                self.assertIn(f"XaiverPvpPractice.Build{code}PvP()", pve)
                self.assertIn(f"Build{code}PvP()", pvp)
                self.assertIn(f"Build{code}Rotation()", runner)
                self.assertNotRegex(pvp, r"\b(UseAction|ActionManager|ObjectTable|ClientState)\b")

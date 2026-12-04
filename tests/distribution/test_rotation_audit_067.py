import re
import unittest
from pathlib import Path


AUDIT = Path(__file__).resolve().parents[2] / "docs" / "audit-067"


class RotationAudit067(unittest.TestCase):
    def test_all_21_jobs_are_present_with_three_source_families(self):
        groups = {
            "tank.md": {"PLD", "WAR", "DRK", "GNB"},
            "healer.md": {"WHM", "SCH", "AST", "SGE"},
            "melee-other.md": {"MNK", "NIN", "SAM", "VPR"},
            "melee-reported.md": {"DRG", "RPR"},
            "ranged.md": {"BRD", "DNC"},
            "machinist.md": {"MCH"},
            "caster.md": {"BLM", "SMN", "RDM", "PCT"},
        }
        self.assertEqual(len(set().union(*groups.values())), 21)
        for file, jobs in groups.items():
            with self.subTest(file=file):
                body = (AUDIT / file).read_text()
                self.assertTrue(jobs.issubset(set(re.findall(r"(?<![A-Z])[A-Z]{3}(?![A-Z])", body))))
                self.assertIn("thebalanceffxiv.com", body.lower())
                self.assertIn("rotationsolverreborn", body.lower())
                self.assertRegex(body, r"(?i)prome(rotation)?|mirukuacr|pracr")

    def test_index_states_that_live_acceptance_is_separate(self):
        index = (AUDIT / "README.md").read_text()
        self.assertIn("以 The Balance", index)
        self.assertIn("待實機", index)

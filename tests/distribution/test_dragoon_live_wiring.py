import unittest
from pathlib import Path


class DragoonLiveWiringTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        path = Path(__file__).resolve().parents[2] / "src" / "DalamudPlugin" / "MeleeAutoRotation.cs"
        cls.source = path.read_text(encoding="utf-8")
        cls.block = cls.source.split("case 22: // Dragoon:", 1)[1].split("case 30: // Ninja:", 1)[0]

    def test_dot_and_both_positional_branches_follow_live_target_and_combo(self):
        self.assertIn("Remaining(XaiverDragoonPolicy.ChaoticSpring, onTarget: true)", self.block)
        self.assertIn("Remaining(XaiverDragoonPolicy.ChaosThrust, onTarget: true)", self.block)
        self.assertIn('Prev("Fang and Claw") ? DragoonFinish("Fang and Claw")', self.block)
        self.assertIn('Prev("Wheeling Thrust") ? DragoonFinish("Wheeling Thrust")', self.block)
        self.assertIn('if (adjusted.Name == "Drakesbane") return adjusted;', self.block)

    def test_weaves_use_actual_next_gcd_and_observed_native_procs(self):
        self.assertIn("MayUseLifeSurge(nextDragoonGcd.Name, actor.Level", self.block)
        self.assertIn('var mirage = diveSeconds > 0 ? Target("Mirage Dive") : default;', self.block)
        self.assertIn('var starcross = starcrossSeconds > 0 ? Target("Starcross") : default;', self.block)
        self.assertIn('var rise = riseSeconds > 0 ? Target("Rise of the Dragon") : default;', self.block)
        self.assertIn('var nastrond = nastrondSeconds > 0 ? First(Target("Nastrond")', self.block)
        self.assertNotIn('Target("Stardiver")', self.block)
        self.assertNotIn('Target("Dragonfire Dive")', self.block)

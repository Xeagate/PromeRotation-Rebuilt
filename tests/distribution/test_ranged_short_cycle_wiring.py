from pathlib import Path
import unittest


class RangedShortCycleWiring(unittest.TestCase):
    def test_observed_paeon_and_accepted_dance_limit_real_weave_slots(self):
        src = Path(__file__).parents[2] / "src/DalamudPlugin"
        preview = (src / "PvE/RangedLivePreview.cs").read_text()
        driver = (src / "PvE/RangedAutoRotation.cs").read_text()
        self.assertIn("shortGcd || XaiverRangedAutoPolicy.IsBardFullPaeonCycle", preview)
        self.assertIn("shortGcd: policy.ShortGcd || acceptedShortDanceCycle", driver)
        submit = driver.split("private unsafe bool Submit(", 1)[1]
        self.assertLess(submit.index("manager->UseAction("), submit.index("acceptedShortDanceCycle ="))
        self.assertIn("XaiverRangedAutoPolicy.IsDancerShortDanceCycle(action.Row)", submit)


if __name__ == "__main__":
    unittest.main()

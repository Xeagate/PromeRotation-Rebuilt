from pathlib import Path
import unittest


class MachinistQueenWindow(unittest.TestCase):
    def test_adapter_uses_live_gauges_and_separate_opener_and_repeating_lanes(self):
        source = (Path(__file__).parents[2] / "src/DalamudPlugin/MachinistAutoRotation.cs").read_text()
        self.assertIn('ShouldDeployQueen(window, gauge.Battery,', source)
        self.assertIn('now - openerExcavatorAt <= 6_000', source)
        self.assertIn('if (!deploy || !TryUse(manager, "Rook Autoturret", "Automaton Queen"', source)
        self.assertIn("ShouldReserveHypercharge(wildfire, gauge.Heat, freeHeatSeconds, nextHeat)", source)
        self.assertIn("MayUseFullMetalInWindow(wildfire, fullMetalSeconds, wildfireRemaining,", source)
        self.assertIn("if (!deploy && window.Phase == XaiverBurstPhase.Unknown && gauge.Battery == 100", source)

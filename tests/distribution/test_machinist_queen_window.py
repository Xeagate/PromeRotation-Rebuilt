from pathlib import Path
import unittest


class MachinistQueenWindow(unittest.TestCase):
    def test_adapter_uses_live_gauges_and_separate_opener_and_repeating_lanes(self):
        text = (Path(__file__).parents[2] / "src/DalamudPlugin/MachinistAutoRotation.cs").read_text()
        self.assertIn("ShouldDeployQueen(window, gauge.Battery,", text)
        self.assertIn("now - openerExcavatorAt <= 6_000", text)
        self.assertIn('ResolveAction(manager, "Rook Autoturret", "Automaton Queen", expected)', text)
        self.assertIn("GetActionStatus(ActionType.Action, row, NoExplicitTarget)", text)
        self.assertIn("ShouldReserveHypercharge(wildfire, gauge.Heat, freeHeatSeconds, nextHeat)", text)
        self.assertIn("MayUseFullMetalInWindow(", text)
        self.assertIn("XaiverBatteryPlanner.ForecastHorizon(horizonInput, elapsedCombat)", text)

    def test_queen_precedes_short_charge_only_inside_the_same_legal_budget(self):
        text = (Path(__file__).parents[2] / "src/DalamudPlugin/MachinistAutoRotation.cs").read_text()
        start = text.index("var legalWeave = XaiverWeaveBudget.CanWeave")
        queen = text.index("legalWeave && queenFirst", start)
        charge = text.index("TryBestDamageCharge(", queen)
        used = text.index("weavesUsed++;", charge)
        self.assertLess(queen, charge)
        self.assertLess(charge, used)
        self.assertIn("!postponedBatteryTool", text)
        self.assertIn("先用不加電的技能", text)

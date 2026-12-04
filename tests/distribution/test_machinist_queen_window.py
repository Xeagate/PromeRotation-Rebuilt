from pathlib import Path
import unittest


class MachinistQueenWindow(unittest.TestCase):
    def test_adapter_uses_live_gauges_and_separate_opener_and_repeating_lanes(self):
        text = (Path(__file__).parents[2] / "src/DalamudPlugin/MachinistAutoRotation.cs").read_text()
        self.assertIn("ShouldDeployQueen(window, gauge.Battery,", text)
        self.assertIn("XaiverMachinistLivePolicy.IsOpeningQueen(gauge.Battery, opening", text)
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

    def test_opener_keeps_native_confirmation_in_the_live_path(self):
        text = (Path(__file__).parents[2] / "src/DalamudPlugin/MachinistAutoRotation.cs").read_text()
        slots = text.index("var legalWeave = XaiverWeaveBudget.CanWeave")
        self.assertLess(text.index("openQueen ||", slots), text.index("TryWeave(", slots))
        gcd = text.index("if (TryOpeningTool(manager, level, now))")
        self.assertLess(text.index("if (fullMetalPending && !reassembled)", gcd),
                        text.index("CanUseFullMetal(level, fullMetalNow", gcd))
        self.assertIn("WaitForOpenerExcavator(openerStep", text)
        self.assertIn("ReadWeaponToolRecast(manager, ChainSawRow)", text)
        self.assertNotIn("shortCycle = gauge.IsOverheated ||", text)

    def test_nine_second_tool_guard_covers_all_automatic_hypercharge_paths(self):
        text = (Path(__file__).parents[2] / "src/DalamudPlugin/MachinistAutoRotation.cs").read_text()
        self.assertIn("tools.Drill, tools.AirAnchor, tools.ChainSaw", text)
        self.assertIn("var canHypercharge = !delayHyperchargeForTools && !delayHyperchargeForBattery", text)
        self.assertIn("var canOpenWildfire = !delayHyperchargeForTools", text)
        self.assertIn("gauge.IsOverheated, remaining, canWildfire, canHypercharge,", text)
        self.assertIn('if (canHypercharge &&\n            TryUse(manager, "Hypercharge"', text)

    def test_opening_and_forecast_share_enabled_overheat_shot_checks(self):
        text = (Path(__file__).parents[2] / "src/DalamudPlugin/MachinistAutoRotation.cs").read_text()
        self.assertIn("RookRow =>", text)
        self.assertIn("QueenRow =>", text)
        self.assertIn("action.ClassJobCategory.RowId == MachinistCategory", text)
        self.assertIn("hasOverheatShot && !fullMetalReady", text)
        self.assertIn('hasOverheatShot ? ReadEnabledRecast(manager, "Hypercharge")', text)
        self.assertIn("IsDamageToolReadyForNextGcd(manager, level, remaining)", text)

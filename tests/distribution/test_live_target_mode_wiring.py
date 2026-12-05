from pathlib import Path
import unittest


class LiveTargetModeWiring(unittest.TestCase):
    def test_auto_selects_and_manual_follows_without_target_assignment(self):
        d = Path(__file__).parents[2] / "src/DalamudPlugin"
        driver = (d / "PvE/CombatAutoRotation.cs").read_text()
        selector = (d / "PvE/XaiverTargetSelector.cs").read_text()
        self.assertIn("XaiverTargetSelector.Select(actor, XaiverTargetPriority.Manual, session.Target)", driver)
        self.assertIn("XaiverTargetSelector.Select(actor, Plugin.AutoTargetPriority, session.Target, dragonLine, area)", driver)
        self.assertIn("session = session with { Target = target.GameObjectId };", driver)
        self.assertIn("executor.Update(actor, target)", driver)
        self.assertIn("XaiverPveAdapterKind.Machinist => machinist", driver)
        self.assertIn("XaiverPveAdapterKind.Ranged => ranged", driver)
        self.assertNotIn("Plugin.TargetManager.Target =", driver + selector)
        self.assertIn("StatusFlags.InCombat", selector)

    def test_last_overheat_gcd_does_not_get_extra_weave_after_buff_falls_off(self):
        d = Path(__file__).parents[2] / "src/DalamudPlugin"
        machinist = (d / "PvE/MachinistAutoRotation.cs").read_text()
        self.assertIn("shortAcceptedCycle || XaiverWeaveBudget.IsShortCycle(cycle)", machinist)
        self.assertLess(machinist.index('TryUse(manager, "Heat Blast", "Blazing Shot", targetId)'),
                        machinist.index("shortAcceptedCycle = true;"))
        self.assertIn("XaiverWeaveBudget.CanFitTwo(remaining)", machinist)
        self.assertIn("weavesUsed++;", machinist)

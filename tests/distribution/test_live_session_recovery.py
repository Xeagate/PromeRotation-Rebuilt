import unittest
from pathlib import Path

PLUGIN = Path(__file__).resolve().parents[2] / "src" / "DalamudPlugin"


class LiveSessionRecovery(unittest.TestCase):
    def test_only_healers_continue_without_a_hostile_target(self):
        body = (PLUGIN / "CombatAutoRotation.cs").read_text()
        self.assertIn('first == null && XaiverRoleLab.Find(armed.Job).Role != "Healer"', body)
        self.assertIn("if (supportSession) healer.Update(actor, null);", body)
        self.assertIn("supportSession = isHealer;", body)
        self.assertIn("supportSession = false;", body)
        self.assertIn("first?.GameObjectId ?? 0", body)

    def test_target_exceptions_do_not_admit_unengaged_non_dummy_targets(self):
        target = (PLUGIN / "XaiverTargetSelector.cs").read_text()
        self.assertIn("!IsFighting(enemy) || !engagedTargets.Contains(enemy.TargetObjectId)", target)
        self.assertIn("if (best is null && Plugin.TargetManager.Target is IBattleNpc selected", target)
        self.assertIn("if (attacked == 0) return IsSelectedEngagedDummy(enemy)", target)
        self.assertIn("22 when dragonLine => 10", target)
        self.assertIn("21 or 32 or 37 => 20", target)
        self.assertIn("(!withinOrdinaryRange && bestWithinOrdinaryRange)", target)


    def test_action_stall_is_reported_without_restarting_or_changing_modes(self):
        body = (PLUGIN / "CombatAutoRotation.cs").read_text()
        read = body.split("public string Status", 1)[1].split("internal static string? StartBlockedReason", 1)[0]
        self.assertIn("Plugin.IsTraining", read)
        self.assertIn("Math.Max(targetReadyAt, Plugin.Trace.LatestAcceptedAt)", read)
        self.assertIn("8 秒未送出技能", read)
        self.assertNotIn("Stop(", read)
        self.assertNotIn("Start(", read)

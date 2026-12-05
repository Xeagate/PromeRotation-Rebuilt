import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
SOURCE = (ROOT / "src/DalamudPlugin/PvE/MeleeAutoRotation.cs").read_text()


class NinjaTenChiJinWiring(unittest.TestCase):
    def test_uses_native_slots_and_keeps_target(self):
        source = SOURCE.split("if (Remaining(XaiverNinjaTenChiJin.ActiveStatus) > 0)", 1)[1].split("ActionChoice MudraInput", 1)[0]
        for slot in ("Ten", "Chi", "Jin"):
            self.assertIn(f"m->GetAdjustedActionId(XaiverNinjaTenChiJin.{slot})", source)
        self.assertIn("tcjTarget != enemy", source)
        self.assertIn("m->GetActionStatus(ActionType.Action, row, on) == 0", source)
        self.assertIn("tcjLastSubmitted = row", source)
        self.assertNotIn("IsMoving", source)

    def test_starts_pve_ability_and_waits_for_actual_status(self):
        ninja = SOURCE.split("case 30: // Ninja", 1)[1].split("case 34:", 1)[0]
        self.assertIn('Around("Ten Chi Jin")', ninja)
        self.assertIn('Target("Ten Chi Jin","Tenri Jindo")', ninja)
        self.assertIn("XaiverNinjaTenChiJin.CanStart(actor.Level", ninja)
        self.assertNotIn("IsMoving", ninja)
        self.assertIn("action.Id == XaiverNinjaTenChiJin.ActionRow", SOURCE)
        self.assertIn("if (tcjPendingUntil > now) return;", SOURCE)

    def test_kassatsu_gets_first_legal_weave_and_precedes_tcj(self):
        ninja = SOURCE.split("case 30: // Ninja", 1)[1].split("case 34:", 1)[0]
        self.assertIn("var startTcj = weave && !holdTcjForKassatsu", ninja)
        self.assertIn("kassatsu, startTcj,", ninja)
        self.assertIn("holdPlainMudraForKassatsu = kassatsuPending", ninja)
        self.assertIn("bool powered = kassatsuActive && route == kassatsuRoute", ninja)
        self.assertIn("actor.Level >= 76", ninja)
        self.assertIn("kassatsuPendingUntil = now + 1100", SOURCE)

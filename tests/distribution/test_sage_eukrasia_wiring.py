"""Checks ownership, adjusted-action checks and friendly priority in the live adapter."""
from pathlib import Path
import unittest


class SageEukrasiaWiring(unittest.TestCase):
    def test_eukrasia_follows_only_observed_adapter_owned_state(self):
        src = (Path(__file__).parents[2] / "src/DalamudPlugin/PvE/HealerAutoRotation.cs").read_text()
        self.assertIn('if (sage.Eukrasia)', src)
        self.assertIn('sagePreparation.OwnsPreparation ? ChooseSageDot(true) : default', src)
        self.assertIn('if (sagePreparation.AwaitingConfirmation) return default;', src)
        accepted = src.index('XaiverLiveDiagnostics.SubmissionResult(true, action.Row);')
        self.assertLess(src.index('!manager->UseAction(ActionType.Action, action.Row, action.Target)'), accepted)
        armed = src.index('sagePreparation.Submitted(now);')
        self.assertLess(accepted, armed)
        self.assertIn('var adjusted = m->GetAdjustedActionId(baseRow);', src)
        self.assertIn('names.Contains(chosen.Name)', src)

    def test_do_not_aim_at_another_enemy_or_prefer_damage_over_healing(self):
        src = (Path(__file__).parents[2] / "src/DalamudPlugin/PvE/HealerAutoRotation.cs").read_text()
        self.assertLess(src.index('if (need.Target != 0)'), src.index('_ => ChooseSageDamage()'))
        self.assertIn('var chosen = Ready(parent, areaDot ? Self : to, names);', src)
        self.assertIn('s.SourceId == actor.EntityId', src)

from pathlib import Path
import unittest

PLUGIN = Path(__file__).resolve().parents[2] / "src/DalamudPlugin"


class LaunchFailureRecoveryWiring(unittest.TestCase):
    def test_ranged_start_reloads_the_native_catalog(self):
        preview = (PLUGIN / "PvE/RangedLivePreview.cs").read_text()
        start = preview.split("internal bool HasStarter", 1)[1].split("private static Dictionary", 1)[0]
        self.assertLess(start.index("catalogs.Remove(job)"), start.index("Catalog(job).ContainsKey(rules.StarterAction)"))

    def test_timeline_exception_does_not_stop_or_send_regular_rotation_in_same_frame(self):
        plugin = (PLUGIN / "Plugin.cs").read_text()
        frame = plugin.split("bool suppress;", 1)[1].split("private void OnCommand", 1)[0]
        failed_timeline = frame.split("catch (System.Exception ex)", 1)[1].split("autoRotation.Update(suppress)", 1)[0]
        self.assertIn("TimelineExecutor.Forget();", failed_timeline)
        self.assertIn("TimelinePlayback.Stop(", failed_timeline)
        self.assertIn("return;", failed_timeline)
        self.assertNotIn("autoRotation.Stop", failed_timeline)
        self.assertIn("autoRotation.Stop", frame.split("autoRotation.Update(suppress)", 1)[1])

    def test_activating_a_job_distinguishes_validation_failure_and_runtime_exception(self):
        driver = (PLUGIN / "PvE/CombatAutoRotation.cs").read_text()
        activate = driver.split("private bool ActivateSession", 1)[1].split("private IRotation?", 1)[0]
        self.assertIn("{startingJob} 啟動失敗：{executor.Status}", activate)
        self.assertIn("讀取遊戲技能資料時發生錯誤", activate)
        self.assertLess(activate.index("catch (Exception ex)"), activate.index("activeRotation = executor"))

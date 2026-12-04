using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverFloatingControlStateTests
{
    internal static void Run()
    {
        var ui = new XaiverFloatingControlState();
        if (ui.IsEnabled || ui.Observe(true, true) != XaiverRotationPhase.Off)
            throw new Exception("Off cannot activate even with a valid combat target.");
        ui.Select(XaiverFloatingMode.Auto);
        if (ui.Selected != XaiverFloatingMode.Auto || !ui.IsEnabled ||
            ui.Observe(false, true) != XaiverRotationPhase.WaitingForCombat)
            throw new Exception("Auto should preselect outside combat and must not cast outside combat.");
        ui.Select(XaiverFloatingMode.Manual);
        if (ui.Selected != XaiverFloatingMode.Manual || !ui.IsEnabled ||
            ui.Observe(false, true) != XaiverRotationPhase.WaitingForCombat ||
            ui.Observe(true, false) != XaiverRotationPhase.WaitingForTarget ||
            ui.Observe(true, true) != XaiverRotationPhase.Active ||
            ui.Observe(false, true) != XaiverRotationPhase.WaitingForCombat)
            throw new Exception("Manual must arm, wait for the right target, and keep its selection between pulls.");
        ui.Select(XaiverFloatingMode.Off);
        if (ui.IsEnabled || ui.Observe(true, true) != XaiverRotationPhase.Off)
            throw new Exception("Off must disarm a queued or active rotation.");
    }
}

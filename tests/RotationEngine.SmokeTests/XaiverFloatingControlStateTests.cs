using PromeRotation.Rebuilt.Engine;
namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverFloatingControlStateTests
{
    internal static void Run()
    {
        var ui = new XaiverFloatingControlState();
        var running = false;
        var valid = false;
        var starts = 0;
        var stops = 0;
        void Start() { starts++; if (valid) running = true; }
        void Stop() { stops++; running = false; }

        ui.Select(XaiverFloatingMode.Auto, running, Start, Stop);
        if (starts != 1 || ui.VisibleMode(running) != XaiverFloatingMode.Off)
            throw new Exception("A blocked start must not display Auto.");
        valid = true;
        ui.Select(XaiverFloatingMode.Auto, running, Start, Stop);
        if (starts != 2 || ui.VisibleMode(running) != XaiverFloatingMode.Auto)
            throw new Exception("Auto must use the start callback and show the actual state.");
        ui.Select(XaiverFloatingMode.Manual, running, Start, Stop);
        if (stops != 1 || ui.VisibleMode(running) != XaiverFloatingMode.Manual)
            throw new Exception("Manual must stop auto.");
        ui.Select(XaiverFloatingMode.Off, running, Start, Stop);
        if (starts != 2 || stops != 1 || ui.VisibleMode(running) != XaiverFloatingMode.Off)
            throw new Exception("Off must not implicitly restart the cycle.");
        running = true;
        if (ui.VisibleMode(running) != XaiverFloatingMode.Auto)
            throw new Exception("The floating window must reflect a start from another control.");
        ui.Select(XaiverFloatingMode.Off, running, Start, Stop);
        if (stops != 2 || ui.VisibleMode(running) != XaiverFloatingMode.Off)
            throw new Exception("Off must stop a real running session.");
    }
}

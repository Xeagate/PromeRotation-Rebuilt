using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverAutoRunTests
{
    internal static void Run()
    {
        var armed = new XaiverAutoRun(19, 101, 200, 300);
        if (!armed.CanContinue(armed, inCombat: true, inPvP: false, controlVisible: true))
            throw new Exception("The pinned login, PvE target, and controller should be accepted.");
        foreach (var changed in new[]
                 {
                     armed with { Job = 21 }, armed with { Actor = 102 }, armed with { Target = 0 },
                     armed with { Target = 201 }, armed with { Territory = 301 }, default(XaiverAutoRun)
                 })
            if (armed.CanContinue(changed, true, false, true))
                throw new Exception("The loop continued after the pinned identity changed.");
        if (armed.CanContinue(armed, false, false, true) || armed.CanContinue(armed, true, true, true) ||
            armed.CanContinue(armed, true, false, false) || default(XaiverAutoRun).CanContinue(default, true, false, true))
            throw new Exception("Expected PvP, idle, hidden-controller and unarmed snapshots to fail closed.");
    }
}

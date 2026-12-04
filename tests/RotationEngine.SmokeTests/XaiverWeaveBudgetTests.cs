using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverWeaveBudgetTests
{
    internal static void Run()
    {
        if (!XaiverWeaveBudget.ObservedNewCycle(1.85f, .65f) ||
            XaiverWeaveBudget.ObservedNewCycle(1.65f, 1.9f) ||
            XaiverWeaveBudget.ObservedNewCycle(.72f, .65f) ||
            XaiverWeaveBudget.ObservedNewCycle(float.NaN, .65f))
            throw new Exception("A native GCD restart may be observed after animation lock; a small timer jitter is not a restart.");

        if (!XaiverWeaveBudget.CanWeave(0, 1.75f, false) ||
            !XaiverWeaveBudget.CanWeave(1, 0.96f, false) ||
            XaiverWeaveBudget.CanWeave(2, 1.2f, false) ||
            XaiverWeaveBudget.CanWeave(1, 0.82f, false) ||
            XaiverWeaveBudget.CanWeave(1, 1.3f, false, 0.15f) ||
            XaiverWeaveBudget.CanWeave(1, 0.98f, false, actionLock: 0.85f) ||
            !XaiverWeaveBudget.CanFitTwo(1.75f) ||
            XaiverWeaveBudget.CanFitTwo(1.40f))
            throw new Exception("Ordinary GCD allows two safe slots, never a late, long or locked oGCD.");

        if (!XaiverWeaveBudget.CanWeave(0, 0.9f, true) ||
            XaiverWeaveBudget.CanWeave(1, 1.4f, true) ||
            !XaiverWeaveBudget.IsShortCycle(1.5f) ||
            XaiverWeaveBudget.IsShortCycle(2.5f) ||
            !XaiverWeaveBudget.IsShortCycle(float.NaN) ||
            XaiverWeaveBudget.CanWeave(0, float.NaN, false))
            throw new Exception("Short-cycle and invalid clocks must not grant a second weave.");
    }
}

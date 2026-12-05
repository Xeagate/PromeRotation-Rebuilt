using XaiverRotation.Engine;

namespace XaiverRotation.SmokeTests;

internal static class XaiverWeaveBudgetTests
{
    internal static void Run()
    {
        CheckReasonsAndPolicyParity();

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
    private static void CheckReasonsAndPolicyParity()
    {
        if (XaiverWeaveBudget.Check(0, 1.25f, false) != XaiverWeaveCheck.Allowed ||
            XaiverWeaveBudget.Check(1, 1.25f, true) != XaiverWeaveCheck.ShortCycleLimit ||
            XaiverWeaveBudget.Check(2, 1.25f, false) != XaiverWeaveCheck.CycleLimit ||
            XaiverWeaveBudget.Check(0, 1.25f, false, .05f) != XaiverWeaveCheck.AnimationLock ||
            XaiverWeaveBudget.Check(1, .80f, false) != XaiverWeaveCheck.WouldClipGcd ||
            XaiverWeaveBudget.Check(0, float.NaN, false) != XaiverWeaveCheck.InvalidTiming ||
            XaiverMachinistLivePolicy.CheckOverheatDamageWeave(0, .76f, 0) != XaiverWeaveCheck.Allowed ||
            XaiverMachinistLivePolicy.CheckOverheatDamageWeave(0, .75f, 0) != XaiverWeaveCheck.WouldClipGcd)
            throw new Exception("Weave diagnostics must preserve the distinction between limits, lock, timing and the faster charge path.");

        foreach (var count in new[] { -1, 0, 1, 2, 3 })
        foreach (var shortCycle in new[] { false, true })
        foreach (var left in new[] { float.NaN, float.PositiveInfinity, -.1f, 0f, .75f, .76f, .86f, .87f, .88f, 1.5f, 1.75f, 1.76f, 2.5f, 10f, 10.01f })
        foreach (var animationLock in new[] { float.NaN, -.01f, 0f, .005f, .01f, .011f, .5f })
        foreach (var actionLock in new[] { float.NaN, .44f, .45f, .65f, 2f, 2.01f })
        {
            var previous = count >= 0 && count < (shortCycle ? 1 : 2) &&
                float.IsFinite(left) && left is > 0 and <= 10 &&
                float.IsFinite(animationLock) && animationLock is >= 0 and <= .01f &&
                float.IsFinite(actionLock) && actionLock is >= .45f and <= 2 &&
                left >= animationLock + actionLock + .22f;
            var allowed = XaiverWeaveBudget.CanWeave(count, left, shortCycle, animationLock, out var reason, actionLock);
            if (allowed != previous || allowed != (reason == XaiverWeaveCheck.Allowed))
                throw new Exception("Diagnostic reporting must not change the former weave eligibility rules.");

            var previousOverheat = count == 0 && float.IsFinite(left) && left is >= .76f and <= 1.75f &&
                float.IsFinite(animationLock) && animationLock is >= 0 and <= .01f;
            if (XaiverMachinistLivePolicy.CanWeaveOverheatDamage(count, left, animationLock) != previousOverheat)
                throw new Exception("Diagnostic reporting must not change the former Overheat charge rules.");
        }
    }

}

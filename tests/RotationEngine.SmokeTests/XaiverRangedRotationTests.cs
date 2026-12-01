using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverRangedRotationTests
{
    public static void Run()
    {
        var bardReady = new HashSet<XaiverBardAction>
        {
            XaiverBardAction.ApexArrow, XaiverBardAction.SingleProc, XaiverBardAction.AreaProc,
            XaiverBardAction.SingleCharge, XaiverBardAction.AreaCharge, XaiverBardAction.PitchPerfect
        };
        var bardBurst = XaiverRangedRotation.EvaluateBard(true, true, true, true, true,
            true, 80, 3, true, bardReady);
        if (bardBurst != new XaiverRangedPlan<XaiverBardAction>(XaiverBardAction.ApexArrow, XaiverBardAction.PitchPerfect))
            throw new Exception("BRD burst and capped Repertoire priorities failed.");

        var bardReserve = XaiverRangedRotation.EvaluateBard(true, true, true, true, true,
            false, 80, 2, true, bardReady);
        if (bardReserve != new XaiverRangedPlan<XaiverBardAction>(XaiverBardAction.AreaProc, XaiverBardAction.AreaCharge))
            throw new Exception("BRD reserve policy or shared-charge AoE selection failed.");

        var bardLocked = XaiverRangedRotation.EvaluateBard(true, true, false, false, false,
            true, 100, 3, true, bardReady);
        if (bardLocked.Gcd != XaiverBardAction.None || bardLocked.OffGcd != XaiverBardAction.None)
            throw new Exception("BRD ignored GCD and weave availability.");

        var dancerReady = new HashSet<XaiverDancerAction>
        {
            XaiverDancerAction.SaberDance, XaiverDancerAction.DanceOfTheDawn, XaiverDancerAction.AreaCombo,
            XaiverDancerAction.SingleCombo, XaiverDancerAction.FanDance, XaiverDancerAction.FanDanceII,
            XaiverDancerAction.NextDanceStep, XaiverDancerAction.DanceFinish
        };
        var dancerBelowCost = XaiverRangedRotation.EvaluateDancer(true, true, true, true, true,
            true, 49, 0, false, XaiverDancerAction.None, dancerReady);
        if (dancerBelowCost != new XaiverRangedPlan<XaiverDancerAction>(XaiverDancerAction.AreaCombo, XaiverDancerAction.None))
            throw new Exception("DNC spent unavailable Esprit or feathers.");

        var dancerAtCost = XaiverRangedRotation.EvaluateDancer(true, true, false, true, true,
            true, 50, 1, false, XaiverDancerAction.None, dancerReady);
        if (dancerAtCost != new XaiverRangedPlan<XaiverDancerAction>(XaiverDancerAction.DanceOfTheDawn, XaiverDancerAction.FanDance))
            throw new Exception("DNC did not select the ready action upgrades at exact resource costs.");

        var activeDance = XaiverRangedRotation.EvaluateDancer(true, true, false, true, true,
            true, 100, 4, true, XaiverDancerAction.NextDanceStep, dancerReady);
        if (activeDance != new XaiverRangedPlan<XaiverDancerAction>(XaiverDancerAction.NextDanceStep, XaiverDancerAction.None))
            throw new Exception("DNC did not restrict the active dance to the observed next step.");

        dancerReady.Remove(XaiverDancerAction.NextDanceStep);
        var unavailableStep = XaiverRangedRotation.EvaluateDancer(true, true, false, true, true,
            true, 100, 4, true, XaiverDancerAction.NextDanceStep, dancerReady);
        if (unavailableStep.Gcd != XaiverDancerAction.None || unavailableStep.OffGcd != XaiverDancerAction.None)
            throw new Exception("DNC substituted a different action for an unavailable dance step.");
    }
}

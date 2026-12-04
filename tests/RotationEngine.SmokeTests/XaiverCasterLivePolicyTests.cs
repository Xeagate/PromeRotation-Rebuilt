using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverCasterLivePolicyTests
{
    internal static void Run()
    {
        if (XaiverCasterLivePolicy.CanBeginCast(2500, false) || !XaiverCasterLivePolicy.CanBeginCast(0, false) ||
            !XaiverCasterLivePolicy.CanBeginCast(2500, true) || XaiverCasterLivePolicy.CanBeginCast(-1, true))
            throw new Exception("Caster moving/invalid readiness was not rejected.");
        if (!XaiverCasterLivePolicy.CanBeginRedMelee(50, 50, 3) ||
            XaiverCasterLivePolicy.CanBeginRedMelee(50, 50, 3.1f) ||
            XaiverCasterLivePolicy.CanBeginRedMelee(49, 50, 0) ||
            XaiverCasterLivePolicy.CanBeginRedMelee(50, 50, float.NaN))
            throw new Exception("Red Mage physical range or resource gates regressed.");
        if (!XaiverCasterLivePolicy.CanBeginRedMelee(50, 50, 8f, area: true) ||
            XaiverCasterLivePolicy.CanBeginRedMelee(50, 50, 8.1f, area: true) ||
            XaiverCasterLivePolicy.CanBeginRedMelee(50, 50, 8f, area: false))
            throw new Exception("RDM must distinguish aimed AoE melee range from single-target range.");
    }
}

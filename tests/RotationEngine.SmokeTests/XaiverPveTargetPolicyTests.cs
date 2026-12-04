using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverPveTargetPolicyTests
{
    internal static void Run()
    {
        // Exercise every combination: neither enemy signal may override PvP, out of combat,
        // player death or an absent, dead, friendly or untargetable battle target.
        for (var bits = 0; bits < 128; bits++)
        {
            bool Has(int bit) => (bits & (1 << bit)) != 0;
            var result = XaiverPveTargetPolicy.Allows(Has(0), Has(1), Has(2),
                Has(3), Has(4), Has(5), Has(6));
            var expected = (bits & 31) == 29 && (bits & 96) != 0;
            if (result != expected)
                throw new Exception($"PvE target policy regression at mask {bits}");
        }
    }
}

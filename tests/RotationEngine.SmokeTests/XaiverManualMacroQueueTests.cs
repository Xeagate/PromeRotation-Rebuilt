using XaiverRotation.Engine;

namespace XaiverRotation.SmokeTests;

internal static class XaiverManualMacroQueueTests
{
    internal static void Run()
    {
        for (var flags = 0; flags < 64; flags++)
        {
            bool Has(int bit) => (flags & (1 << bit)) != 0;
            var actual = XaiverManualMacroQueuePolicy.Allows(
                Has(0), Has(1), Has(2), Has(3), Has(4) ? 16498u : 0u, Has(5));
            if (actual != (flags == 31))
                throw new Exception($"Manual macro queue gate failed for flag combination {flags}.");
        }
        Console.WriteLine("PASS: 64 manual macro queue gate combinations (offline).");
    }
}

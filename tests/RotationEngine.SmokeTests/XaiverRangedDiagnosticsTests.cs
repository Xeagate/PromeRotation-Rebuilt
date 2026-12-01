using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverRangedDiagnosticsTests
{
    public static void Run()
    {
        if (XaiverRangedDiagnostics.InspectBard(50, 20, 30).Count != 0 ||
            XaiverRangedDiagnostics.InspectBard(100, 0, 30).Count != 2 ||
            XaiverRangedDiagnostics.InspectBard(0, 45, 30).Count != 1)
            throw new Exception("Bard diagnostic regression.");
        if (XaiverRangedDiagnostics.InspectDancer(50, 2, false).Count != 0 ||
            XaiverRangedDiagnostics.InspectDancer(100, 4, true).Count != 3 ||
            XaiverRangedDiagnostics.InspectDancer(0, 0, true).Count != 1)
            throw new Exception("Dancer diagnostic regression.");

        if (XaiverRangedDiagnostics.AdviseBard(100, 0, 30, true, true).Count != 2 ||
            XaiverRangedDiagnostics.AdviseBard(100, 0, 30, false, true).Count != 0 ||
            XaiverRangedDiagnostics.AdviseBard(100, 0, 30, true, false).Count != 0 ||
            XaiverRangedDiagnostics.AdviseDancer(100, 4, true, true, true).Count != 3 ||
            XaiverRangedDiagnostics.AdviseDancer(100, 4, true, false, true).Count != 0 ||
            XaiverRangedDiagnostics.AdviseDancer(100, 4, true, true, false).Count != 0)
            throw new Exception("Ranged advisory combat gating regression.");
        Reject(() => XaiverRangedDiagnostics.AdviseBard(double.NaN, 20, 30, false, false));
        Reject(() => XaiverRangedDiagnostics.AdviseDancer(101, 4, true, false, false));

        Reject(() => XaiverRangedDiagnostics.InspectBard(double.NaN, 20, 30));
        Reject(() => XaiverRangedDiagnostics.InspectBard(101, 20, 30));
        Reject(() => XaiverRangedDiagnostics.InspectBard(50, -1, 30));
        Reject(() => XaiverRangedDiagnostics.InspectBard(50, 46, 30));
        Reject(() => XaiverRangedDiagnostics.InspectBard(50, 20, 46));
        Reject(() => XaiverRangedDiagnostics.InspectDancer(double.PositiveInfinity, 2, false));
        Reject(() => XaiverRangedDiagnostics.InspectDancer(-1, 2, false));
        Reject(() => XaiverRangedDiagnostics.InspectDancer(50, -1, false));
        Reject(() => XaiverRangedDiagnostics.InspectDancer(50, 5, false));
    }

    private static void Reject(Action inspect)
    {
        try { inspect(); }
        catch (ArgumentOutOfRangeException) { return; }
        throw new Exception("Invalid ranged diagnostic input was accepted.");
    }
}

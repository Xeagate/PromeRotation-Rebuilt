using XaiverRotation.Engine;

namespace XaiverRotation.SmokeTests;

internal static class XaiverPresentationOptionsTests
{
    internal static void Run()
    {
        if (XaiverPresentationOptions.ScalePercent(0) != 100 ||
            XaiverPresentationOptions.ScalePercent(-1) != 80 ||
            XaiverPresentationOptions.ScalePercent(500) != 130 ||
            Math.Abs(XaiverPresentationOptions.Spacing(120, true) - .9f) > .001f ||
            XaiverPresentationOptions.Spacing(100, false) != 1)
            throw new Exception("Xaiver presentation defaults, scale clamp or compact layout changed.");

        var allModes = Enum.GetValues<XaiverFloatingMode>();
        foreach (var mode in allModes)
        foreach (var pvp in new[] { false, true })
        foreach (var training in new[] { false, true })
        {
            var expected = pvp ? XaiverModeIndicator.PvpOff :
                mode == XaiverFloatingMode.Off ? XaiverModeIndicator.Off :
                training ? XaiverModeIndicator.Practice :
                mode == XaiverFloatingMode.Auto ? XaiverModeIndicator.Auto : XaiverModeIndicator.Manual;
            if (XaiverPresentationOptions.Indicator(pvp, training, mode) != expected)
                throw new Exception("Mode notification and DTR indicator would disagree.");
            foreach (var previous in Enum.GetValues<XaiverModeIndicator>())
                if (XaiverPresentationOptions.Notify(previous, expected, false) ||
                    XaiverPresentationOptions.Notify(previous, expected, true) != (previous != expected) ||
                    XaiverPresentationOptions.Notify(null, expected, true))
                    throw new Exception("Mode notifications must be opt-in and only sent on changes after login.");
        }

        for (var flags = 0; flags < 16; flags++)
        {
            bool Bit(int index) => (flags & (1 << index)) != 0;
            var show = XaiverPresentationOptions.ShowRecord(Bit(0), Bit(1), Bit(2), Bit(3));
            if (show == ((Bit(0) && !Bit(2)) || (Bit(1) && !Bit(3))))
                throw new Exception("Timeline presentation conditions must compose independently.");
        }
        for (uint category = 0; category < 32; category++)
            if (!XaiverPresentationOptions.IncludeRecordRow(category, true) ||
                XaiverPresentationOptions.IncludeRecordRow(category, false) != (category != 4))
                throw new Exception("Timeline ability filtering hid the wrong action type.");
        Console.WriteLine("PASS: presentation limits, mode deduplication and timeline filters.");
    }
}

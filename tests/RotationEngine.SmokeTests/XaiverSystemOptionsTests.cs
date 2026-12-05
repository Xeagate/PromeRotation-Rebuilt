using XaiverRotation.Engine;

namespace XaiverRotation.SmokeTests;

internal static class XaiverSystemOptionsTests
{
    internal static void Run()
    {
        var checkedCases = 0;
        for (var flags = 0; flags < 64; flags++)
        {
            bool Bit(int n) => (flags & (1 << n)) != 0;
            var expected = (flags & 1) != 0 ? XaiverSystemStop.Transition :
                (flags & 2) != 0 ? XaiverSystemStop.Cutscene :
                (flags & 20) == 20 ? XaiverSystemStop.DutyCompleted :
                (flags & 40) == 40 ? XaiverSystemStop.Death : XaiverSystemStop.None;
            if (XaiverSystemOptions.StopReason(Bit(0), Bit(1), Bit(2), Bit(3), Bit(4), Bit(5)) != expected)
                throw new Exception($"System stop boundary failed: {flags}.");
            checkedCases++;
        }
        if (XaiverSystemOptions.TargetRefresh(int.MinValue) != 100 ||
            XaiverSystemOptions.TargetRefresh(int.MaxValue) != 1000 ||
            XaiverSystemOptions.TargetRefresh(350) != XaiverSystemOptions.DefaultTargetRefresh ||
            XaiverSystemOptions.GcdBarHeight(0) != 0 ||
            XaiverSystemOptions.GcdBarHeight(-1) != 8 ||
            XaiverSystemOptions.GcdBarHeight(99) != 32)
            throw new Exception("System setting bounds or old-config fallbacks changed.");
        if (!XaiverSystemOptions.Matches(" hud　冷卻 ", "視窗與提示", "HUD 公共冷卻") ||
            XaiverSystemOptions.Matches("HUD 團滅", "視窗與提示", "HUD 公共冷卻"))
            throw new Exception("Settings search failed mixed CJK/English terms or returned unrelated tabs.");
        Console.WriteLine($"PASS: {checkedCases} system stop combinations and timing, HUD and search boundaries.");
    }
}

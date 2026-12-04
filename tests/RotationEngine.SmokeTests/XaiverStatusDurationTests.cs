using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverStatusDurationTests
{
    internal static void Run()
    {
        static void Expect(float value, bool company, bool permanent, string expected)
        {
            var label = XaiverStatusDuration.Format(value, company, permanent);
            if (label != expected) throw new Exception($"Status duration: expected '{expected}', got '{label}'.");
        }

        Expect(30, true, true, "部隊效果生效"); // status rows 360/362 are both marked IsFcBuff and IsPermanent
        Expect(30, true, false, "部隊效果生效"); // metadata, never the number 30 alone, decides
        Expect(30, false, false, "30.0 秒");
        Expect(30, false, true, "持續生效");
        Expect(0, false, false, "—");
        Expect(-1, false, false, "—");
        Expect(float.NaN, false, false, "—");
        Expect(float.PositiveInfinity, false, false, "—");
        Expect(.02f, false, false, "<0.1 秒");
        Expect(95.2f, false, false, "1 分 36 秒");
        Expect(7200, false, false, "2 小時 00 分");
    }
}

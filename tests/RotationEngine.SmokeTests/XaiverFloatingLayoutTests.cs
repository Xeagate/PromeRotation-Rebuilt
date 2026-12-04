using System.Numerics;
using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverFloatingLayoutTests
{
    public static void Run()
    {
        var compact = XaiverFloatingLayout.Measure(true, 1, 10, 10, 26, 34, 44);
        var open = XaiverFloatingLayout.Measure(false, 1, 10, 10, 26, 34, 44);
        var scaled = XaiverFloatingLayout.Measure(false, 1.5f, 15, 15, 26, 34, 44);
        if (open.Minimum.Y <= 88 || open.Minimum.Y < 44 + 44 + 20 ||
            open.Default.Y < open.Minimum.Y || compact.Maximum.Y != compact.Minimum.Y ||
            compact.Maximum.Y >= open.Minimum.Y ||
            MathF.Abs(scaled.Minimum.Y - open.Minimum.Y * 1.5f) > .01f)
            throw new Exception("The floating panel must fit both complete rows, including invisible hit height and DPI.");

        var title = open.AvailableTitleWidth(306, 26, 54, 34, false);
        var wider = open.AvailableTitleWidth(486, 26, 54, 34, false);
        var collapsedTitle = compact.AvailableTitleWidth(228, 26, 0, 34, true);
        if (title < 100 || collapsedTitle < 90 || wider - title != 180 ||
            title + 26 + 54 + 68 + 4 * open.Gap > 306)
            throw new Exception("The flexible title must make room for every trailing control at the minimum width.");

        if (open.Clamp(new Vector2(510, 155)) != new Vector2(510, 155) ||
            open.Clamp(new Vector2(250, 85)) != open.Minimum ||
            open.Clamp(new Vector2(float.NaN, 0)) != open.Default)
            throw new Exception("The window must restore a valid user size and replace invalid/legacy clipped dimensions.");
    }
}

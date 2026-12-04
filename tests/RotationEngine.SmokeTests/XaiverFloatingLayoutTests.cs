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

        var title = open.AvailableTitleWidth(352, 42, 57, 41, false);
        var wider = open.AvailableTitleWidth(532, 42, 57, 41, false);
        var collapsedTitle = compact.AvailableTitleWidth(280, 42, 0, 41, true);
        if (title < 120 || collapsedTitle < 120 || wider - title != 180 ||
            title + 42 + 57 + 82 + 4 * open.Gap > 352 ||
            collapsedTitle + 42 + 82 + 3 * compact.Gap > 280)
            throw new Exception("The title and version must fit alongside the logo, settings, collapse and lock.");

        const float padding = 10;
        var headerBottom = padding + open.EdgeClearance + open.HeaderHeight;
        var layoutHeight = open.Minimum.Y;
        var railAtMinimum = open.RailTop(headerBottom, layoutHeight, padding);
        var railWhenResized = open.RailTop(headerBottom, layoutHeight + 35, padding);
        if (railAtMinimum < headerBottom + open.Gap ||
            railAtMinimum + open.RailHeight + open.EdgeClearance + padding > layoutHeight ||
            railWhenResized - railAtMinimum != 35)
            throw new Exception("The mode rail must fit between header and bottom ornament and follow the resized window.");

        if (open.Clamp(new Vector2(510, 155)) != new Vector2(510, 155) ||
            open.Clamp(new Vector2(250, 85)) != open.Minimum ||
            open.Clamp(new Vector2(float.NaN, 0)) != open.Default)
            throw new Exception("The window must restore a valid user size and replace invalid/legacy clipped dimensions.");

        var drag = new XaiverFloatingDrag();
        var grab = new Vector2(125, 170);
        var window = new Vector2(100, 140);
        if (drag.Update(grab, held: true, locked: false) is not null)
            throw new Exception("An arbitrary press must not initiate floating-window dragging.");
        drag.Begin(grab, window, locked: false);
        if (drag.Update(grab, held: true, locked: false) != window ||
            drag.Update(new Vector2(480, 530), held: true, locked: false) != new Vector2(455, 500) ||
            drag.Update(new Vector2(float.NegativeInfinity), held: true, locked: false) is not null ||
            drag.Update(grab, held: false, locked: false) is not null ||
            drag.Update(grab, held: true, locked: false) is not null)
            throw new Exception("Header drag must preserve its grab offset outside the item and end on release.");
        drag.Begin(grab, window, locked: false);
        if (drag.Update(grab, held: true, locked: true) is not null ||
            drag.Update(grab, held: true, locked: false) is not null)
            throw new Exception("Locking during a drag must cancel the active capture.");
        drag.Begin(grab, window, locked: true);
        if (drag.Update(grab, held: true, locked: false) is not null)
            throw new Exception("A press while locked cannot move the floating window later.");
    }
}

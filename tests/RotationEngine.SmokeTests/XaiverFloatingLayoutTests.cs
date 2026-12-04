using System.Numerics;
using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverFloatingLayoutTests
{
    public static void Run()
    {
        var compact = XaiverFloatingLayout.Measure(true, 1, 10, 10, 26, 34, 44);
        var compactScaled = XaiverFloatingLayout.Measure(true, 1.5f, 15, 15, 26, 34, 44);
        var open = XaiverFloatingLayout.Measure(false, 1, 10, 10, 26, 34, 44);
        var scaled = XaiverFloatingLayout.Measure(false, 1.5f, 15, 15, 26, 34, 44);
        if (open.Minimum.Y <= 88 || open.Minimum.Y < 44 + 44 + 20 ||
            open.Default.Y < open.Minimum.Y || compact.Maximum.Y != compact.Minimum.Y ||
            compact.Maximum.Y >= open.Minimum.Y ||
            MathF.Abs(scaled.Minimum.Y - open.Minimum.Y * 1.5f) > .01f)
            throw new Exception("The floating panel must fit both complete rows, including invisible hit height and DPI.");

        var (brand, command) = open.ExpandedHeader(300);
        var (wider, wideCommand) = open.ExpandedHeader(480);
        var (scaledBrand, scaledCommand) = scaled.ExpandedHeader(450);
        var compactAvailable = compact.Minimum.X - 20;
        var compactRail = compact.AvailableCompactRailWidth(compactAvailable);
        var compactRailScaled = compactScaled.AvailableCompactRailWidth(compactScaled.Minimum.X - 30);
        var compactOccupied = compactRail + compact.CompactIconWidth + 2 * compact.ActionWidth + 3 * compact.Gap;
        if (brand < 168 || wider <= brand || wideCommand < command ||
            MathF.Abs(brand + 3 * command + open.Gap - 300) > .01f ||
            MathF.Abs(3 * command / 300 - .36f) > .01f ||
            MathF.Abs(scaledBrand - brand * 1.5f) > .01f ||
            MathF.Abs(scaledCommand - command * 1.5f) > .01f ||
            open.ExpandedArtworkSide <= 28 || open.ExpandedArtworkSide + 2 * open.ExpandedCommandInset > open.HeaderHeight ||
            open.RailHeight < 43 ||
            compactRail < 210 || compactOccupied != compactAvailable ||
            MathF.Abs(compactRailScaled - 1.5f * compactRail) > .01f ||
            MathF.Abs(compactScaled.ActionWidth - 1.5f * compact.ActionWidth) > .01f ||
            compact.RailHeight != compact.HeaderHeight)
            throw new Exception("The title and joined command group, and the compact one-row controls, must fit at minimum size and high DPI.");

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
        if (drag.Update(grab + new Vector2(1), held: true, locked: false) is not null || drag.WasDragged ||
            drag.Update(new Vector2(480, 530), held: true, locked: false) != new Vector2(455, 500) || !drag.WasDragged ||
            drag.Update(new Vector2(float.NegativeInfinity), held: true, locked: false) is not null ||
            drag.Update(grab, held: false, locked: false) is not null || !drag.WasDragged ||
            drag.Update(grab, held: true, locked: false) is not null)
            throw new Exception("Header drag must preserve its grab offset outside the item and end on release.");
        drag.Begin(grab, window, locked: false);
        if (drag.WasDragged || drag.Update(grab, held: true, locked: true) is not null ||
            drag.Update(grab, held: true, locked: false) is not null)
            throw new Exception("Locking during a drag must cancel the active capture.");
        drag.Begin(grab, window, locked: true);
        if (drag.Update(grab, held: true, locked: false) is not null)
            throw new Exception("A press while locked cannot move the floating window later.");
    }
}

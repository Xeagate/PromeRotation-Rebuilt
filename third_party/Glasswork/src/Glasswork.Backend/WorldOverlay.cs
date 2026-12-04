using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Dalamud.Bindings.ImGui;
using Glasswork.Game;

namespace Glasswork.Backend;

/// <summary>
/// Markers, labels, rings and lines drawn at positions in the game's world, on ImGui's background draw list for the
/// main viewport, so they sit over the game and under every plugin window. Open a block with <see cref="Begin"/> after
/// the host opened the <see cref="Frame"/>, draw, and close it with <see cref="End"/>. Every call projects through the
/// block's <see cref="IWorldProjector"/>: markers and labels skip themselves where the camera cannot see them, off the
/// viewport, or where the game's own windows cover them; rings and lines clip to the viewport, cut themselves where a
/// window covers them, and drop the stretches behind the camera. Colours and sizes come from the Look and the UI scale,
/// nothing draws glass (the background list sits under the glass layer's captures), nothing moves on its own, and
/// nothing allocates per frame once warm.
/// </summary>
public static class WorldOverlay
{
    /// <summary>The most game windows a ring or a line cuts itself against: every hole the cut takes, more than the game screen keeps.</summary>
    internal const int CoverCapacity = WorldGeometry.MaximumHoles;

    private const int MinimumRingPoints = 24;
    private const int MaximumRingPoints = 128;
    private const int ClippedCapacity = 3 * MaximumRingPoints;
    private const int NearPlaneSteps = 16;

    // A ring takes a segment per this many pixels of its projected circumference, between the two limits above.
    private const float RingSegmentPixels = 6f;

    // The glyph in a marker's head, as a fraction of the head's diameter.
    private const float GlyphProportion = 0.52f;

    // A ring or a line strokes half a SpaceExtraSmall thick by default, half as thick again under increased contrast.
    private const float StrokeProportion = 0.5f;
    private const float ContrastStrokeGrowth = 1.5f;

    // The dark halo under a stroke is this many pixels wider than the stroke on each side, at a UI scale of 1.
    private const float HaloWidth = 1f;

    private static readonly Vector3 Up = Vector3.UnitY;
    private static readonly TextStyle LabelStyle = new(TextRole.Subheadline, FontWeight.Semibold);
    private static readonly Vector3[] Circle = new Vector3[MaximumRingPoints];
    private static readonly Vector2[] Projected = new Vector2[MaximumRingPoints + 1];
    private static readonly Vector2[] Clipped = new Vector2[ClippedCapacity];
    private static readonly Rect[] Covers = new Rect[CoverCapacity];

    // Grown, never shrunk, until a cut fits: the stretches between many windows can need more points than the runs had.
    private static Vector2[] cut = new Vector2[ClippedCapacity];
    private static IWorldProjector? projector;
    private static Look? look;
    private static ImDrawListPtr drawList;
    private static Rect viewport;
    private static Vector3 camera;
    private static float scale = 1f;
    private static float fadeNear;
    private static float fadeFar;
    private static int openedFrame;

    /// <summary>
    /// Opens a block of overlays drawn through <paramref name="projector"/> on ImGui's background draw list for the main
    /// viewport, clipped to the projector's viewport, with the frame's Look and UI scale. With
    /// <paramref name="fadeFar"/> above 0 each overlay fades with its distance from the projector's camera: whole
    /// inside <paramref name="fadeNear"/>, gone past <paramref name="fadeFar"/> (<see cref="WorldGeometry.Fade"/>);
    /// 0 never fades. Throws when a block is already open in this frame; pair with <see cref="End"/>. A block left open
    /// by an earlier frame that threw before its <see cref="End"/> is dropped, so one failing frame never blocks the next.
    /// </summary>
    public static void Begin(IWorldProjector projector, float fadeNear = 0f, float fadeFar = 0f)
    {
        ArgumentNullException.ThrowIfNull(projector);
        if (IsOpen)
        {
            throw new InvalidOperationException("WorldOverlay.Begin was called again before End.");
        }

        openedFrame = Frame.FrameIndex;
        look = Frame.Look;
        scale = Frame.Scale;
        WorldOverlay.projector = projector;
        WorldOverlay.fadeNear = fadeNear;
        WorldOverlay.fadeFar = fadeFar;
        viewport = projector.Viewport;
        camera = fadeFar > 0f ? projector.CameraPosition : default;
        drawList = ImGui.GetBackgroundDrawList(ImGui.GetMainViewport());
        if (!viewport.IsEmpty)
        {
            drawList.PushClipRect(viewport.Min, viewport.Max, true);
        }
    }

    /// <summary>
    /// A teardrop pin whose tip stands on <paramref name="position"/> raised by <paramref name="lift"/> world units,
    /// in <paramref name="color"/> (the Look's accent by default) with a soft shadow, and <paramref name="glyph"/>
    /// (an icon font glyph) in its head, white or the Look's dark ink, whichever reads better on the colour. The head
    /// is <paramref name="size"/> logical units across (the Look's <c>ControlHeight</c> by default) times the UI scale.
    /// Skipped behind the camera, off the viewport, or where the game's UI covers it.
    /// </summary>
    public static void Marker(Vector3 position, ReadOnlySpan<char> glyph, Color? color = null, float size = 0f, float lift = 0f)
    {
        var current = Current();
        var anchor = position + Up * lift;
        var opacity = FadeAt(anchor);
        if (opacity <= 0f || !Projector.TryProject(anchor, out var tip))
        {
            return;
        }

        var radius = (size > 0f ? size : current.ControlHeight) * scale * 0.5f;
        var bounds = PinOutline.Bounds(tip, radius);
        if (!bounds.Overlaps(viewport) || Projector.IsHidden(bounds))
        {
            return;
        }

        var recording = Inspector.PauseRecording();
        DrawPin(current, tip, radius, glyph, (color ?? current.Accent).MultiplyAlpha(opacity), opacity);
        Inspector.ResumeRecording(recording);
    }

    /// <summary>
    /// A capsule centred on <paramref name="position"/> raised by <paramref name="lift"/> world units, on the solid
    /// stand-in of the Look's panel material with its panel border and a soft shadow, holding
    /// <paramref name="text"/> on one line in semibold Subheadline, in <paramref name="color"/> (the Look's label by
    /// default). Skipped behind the camera, off the viewport, or where the game's UI covers it.
    /// </summary>
    public static void Label(Vector3 position, ReadOnlySpan<char> text, Color? color = null, float lift = 0f)
    {
        var current = Current();
        var anchor = position + Up * lift;
        var opacity = FadeAt(anchor);
        if (text.IsEmpty || opacity <= 0f || !Projector.TryProject(anchor, out var center))
        {
            return;
        }

        var textSize = TextPaint.Measure(text, LabelStyle, current, scale);
        var padding = new Vector2(current.SpaceMedium, current.SpaceExtraSmall) * scale;
        var size = textSize + padding * 2f;
        var rect = Rect.FromSize(Round(center - size * 0.5f), size);
        if (!rect.Overlaps(viewport) || Projector.IsHidden(rect))
        {
            return;
        }

        var recording = Inspector.PauseRecording();
        var radius = Corners.All(size.Y * 0.5f);
        Paint.Shadow(drawList, rect, radius, current.CornerStyle, current.ShadowColor.MultiplyAlpha(opacity), current.SpaceSmall * scale,
            new Vector2(0f, current.SpaceExtraSmall * scale * 0.5f));
        Paint.Material(drawList, rect, radius, current.CornerStyle, in current.PanelMaterial, current, null, scale, opacity);
        Paint.Stroke(drawList, rect, radius, current.CornerStyle, current.PanelBorder.MultiplyAlpha(opacity), current.PanelBorderWidth * scale);
        TextPaint.Draw(drawList, rect.Min + padding, text, LabelStyle, (color ?? current.Label).MultiplyAlpha(opacity), current, scale);
        Inspector.ResumeRecording(recording);
    }

    /// <summary>
    /// A circle of <paramref name="radius"/> world units on the ground around <paramref name="center"/>, stroked in
    /// <paramref name="color"/> (the Look's accent by default) <paramref name="thickness"/> logical units thick (half
    /// the Look's <c>SpaceExtraSmall</c> by default) over a dark halo, its inside filled at <paramref name="fill"/>
    /// times the colour's alpha while the whole ring is in view. The ring clips to the viewport, cuts itself where the
    /// game's UI covers it and leaves out the stretches behind the camera.
    /// </summary>
    public static void Ring(Vector3 center, float radius, Color? color = null, float thickness = 0f, float fill = 0f)
    {
        var current = Current();
        var opacity = FadeAt(center);
        if (opacity <= 0f || !(radius > 0f))
        {
            return;
        }

        var count = RingPointCount(center, radius);
        var circle = Circle.AsSpan(0, count);
        WorldGeometry.GroundCircle(center, radius, circle);
        var inFront = true;
        for (var index = 0; index < count; index++)
        {
            inFront &= Project(circle[index], out Projected[index]);
        }

        Projected[count] = Projected[0];
        var paint = (color ?? current.Accent).MultiplyAlpha(opacity);
        var stroke = StrokeWidth(current, thickness);
        var recording = Inspector.PauseRecording();
        var outline = Projected.AsSpan(0, count + 1);
        if (inFront && TryDrawWhole(current, outline, paint, stroke, Math.Clamp(fill, 0f, 1f)))
        {
            Inspector.ResumeRecording(recording);
            return;
        }

        DrawRuns(current, outline, paint, stroke);
        Inspector.ResumeRecording(recording);
    }

    /// <summary>
    /// A straight line from <paramref name="from"/> to <paramref name="to"/> in world units, stroked like a
    /// <see cref="Ring"/>'s outline in <paramref name="color"/> (the Look's accent by default), faded by its nearer end.
    /// The line clips to the viewport, cuts itself where the game's UI covers it, and stops where it passes behind the
    /// camera.
    /// </summary>
    public static void Line(Vector3 from, Vector3 to, Color? color = null, float thickness = 0f)
    {
        var current = Current();
        var opacity = MathF.Max(FadeAt(from), FadeAt(to));
        if (opacity <= 0f)
        {
            return;
        }

        var fromInFront = Project(from, out Projected[0]);
        var toInFront = Project(to, out Projected[1]);
        if (!fromInFront && !toInFront)
        {
            return;
        }

        if (!fromInFront)
        {
            Projected[0] = NearestVisible(to, from);
        }
        else if (!toInFront)
        {
            Projected[1] = NearestVisible(from, to);
        }

        var recording = Inspector.PauseRecording();
        DrawRuns(current, Projected.AsSpan(0, 2), (color ?? current.Accent).MultiplyAlpha(opacity), StrokeWidth(current, thickness));
        Inspector.ResumeRecording(recording);
    }

    /// <summary>Closes the block <see cref="Begin"/> opened in this frame. Throws when none is open.</summary>
    public static void End()
    {
        if (!IsOpen)
        {
            throw new InvalidOperationException("WorldOverlay.End was called without Begin.");
        }

        if (!viewport.IsEmpty)
        {
            drawList.PopClipRect();
        }

        projector = null;
        look = null;
        drawList = default;
    }

    // A block opened in an earlier frame belongs to a frame that threw before End; ImGui has reset that frame's draw
    // lists since, so it is not popped, only forgotten.
    private static bool IsOpen => projector is not null && openedFrame == Frame.FrameIndex;

    private static IWorldProjector Projector => projector!;

    private static Look Current()
    {
        if (!IsOpen || look is null)
        {
            throw new InvalidOperationException("WorldOverlay calls go between WorldOverlay.Begin and WorldOverlay.End.");
        }

        return look;
    }

    private static float FadeAt(Vector3 position)
    {
        if (viewport.IsEmpty)
        {
            return 0f;
        }

        return fadeFar > 0f ? WorldGeometry.Fade(Vector3.Distance(camera, position), fadeNear, fadeFar) : 1f;
    }

    private static bool Project(Vector3 world, out Vector2 screen)
    {
        if (Projector.TryProject(world, out screen))
        {
            return true;
        }

        screen = new Vector2(float.NaN, float.NaN);
        return false;
    }

    // The camera sees a half-space, so between a point in front and one behind there is one crossing; halving the
    // stretch NearPlaneSteps times finds it to a 65,536th of the line, where the projection is far off any screen.
    private static Vector2 NearestVisible(Vector3 visible, Vector3 hidden)
    {
        Projector.TryProject(visible, out var nearest);
        var inside = 0f;
        var outside = 1f;
        for (var step = 0; step < NearPlaneSteps; step++)
        {
            var middle = (inside + outside) * 0.5f;
            if (Projector.TryProject(Vector3.Lerp(visible, hidden, middle), out var screen))
            {
                inside = middle;
                nearest = screen;
                continue;
            }

            outside = middle;
        }

        return nearest;
    }

    private static int RingPointCount(Vector3 center, float radius)
    {
        if (!Projector.TryProject(center, out var middle) ||
            !Projector.TryProject(center + new Vector3(radius, 0f, 0f), out var side) ||
            !Projector.TryProject(center + new Vector3(0f, 0f, radius), out var front))
        {
            return MaximumRingPoints;
        }

        var reach = MathF.Max(Vector2.Distance(middle, side), Vector2.Distance(middle, front));
        var points = MathF.Ceiling(MathF.Tau * reach / RingSegmentPixels);
        return points >= MaximumRingPoints ? MaximumRingPoints : Math.Max(MinimumRingPoints, (int)points);
    }

    private static float StrokeWidth(Look current, float thickness)
    {
        var width = thickness > 0f ? thickness : current.SpaceExtraSmall * StrokeProportion;
        return (current.IncreaseContrast ? width * ContrastStrokeGrowth : width) * scale;
    }

    private static bool TryDrawWhole(Look current, Span<Vector2> outline, Color paint, float stroke, float fill)
    {
        var bounds = Bounds(outline);
        if (!Contains(viewport, bounds) || Projector.IsHidden(bounds.Inflate(stroke)))
        {
            return false;
        }

        var points = outline[..^1];
        if (fill > 0f)
        {
            FillConvex(points, paint.MultiplyAlpha(fill));
        }

        StrokeHalo(current, points, ImDrawFlags.Closed, paint, stroke);
        return true;
    }

    private static void DrawRuns(Look current, ReadOnlySpan<Vector2> points, Color paint, float stroke)
    {
        var clippedCount = WorldGeometry.ClipPolyline(points, viewport, Clipped);
        if (clippedCount == 0)
        {
            return;
        }

        var runs = Clipped.AsSpan(0, clippedCount);
        var coverCount = Projector.CoveringRects(Bounds(runs).Inflate(stroke), Covers);
        if (coverCount > 0)
        {
            var reach = stroke * 0.5f;
            for (var index = 0; index < coverCount; index++)
            {
                Covers[index] = Covers[index].Inflate(reach);
            }

            runs = CutUnderCovers(runs, Covers.AsSpan(0, coverCount));
        }

        var start = 0;
        for (var index = 0; index <= runs.Length; index++)
        {
            if (index < runs.Length && !float.IsNaN(runs[index].X))
            {
                continue;
            }

            if (index - start >= 2)
            {
                StrokeHalo(current, runs[start..index], ImDrawFlags.None, paint, stroke);
            }

            start = index + 1;
        }
    }

    private static Span<Vector2> CutUnderCovers(ReadOnlySpan<Vector2> runs, ReadOnlySpan<Rect> covers)
    {
        int written;
        while (!WorldGeometry.TryCutPolyline(runs, covers, cut, out written))
        {
            Array.Resize(ref cut, cut.Length * 2);
        }

        return cut.AsSpan(0, written);
    }

    private static void StrokeHalo(Look current, ReadOnlySpan<Vector2> points, ImDrawFlags flags, Color paint, float stroke)
    {
        var halo = current.ShadowColor.MultiplyAlpha(paint.A);
        drawList.AddPolyline(ref MemoryMarshal.GetReference(points), points.Length, halo.ToAbgr(), flags, stroke + 2f * HaloWidth * scale);
        drawList.AddPolyline(ref MemoryMarshal.GetReference(points), points.Length, paint.ToAbgr(), flags, stroke);
    }

    // ImGui's anti-aliased fill puts its fringe outside only for clockwise polygons, and a projected ring winds either
    // way depending on where the camera looks from, so a counter-clockwise outline is turned around in place first.
    private static void FillConvex(Span<Vector2> points, Color color)
    {
        var doubledArea = 0f;
        for (var index = 0; index < points.Length; index++)
        {
            var next = points[(index + 1) % points.Length];
            doubledArea += points[index].X * next.Y - next.X * points[index].Y;
        }

        if (doubledArea < 0f)
        {
            points.Reverse();
        }

        drawList.AddConvexPolyFilled(ref MemoryMarshal.GetReference(points), points.Length, color.ToAbgr());
    }

    private static void DrawPin(Look current, Vector2 tip, float radius, ReadOnlySpan<char> glyph, Color fill, float opacity)
    {
        Span<Vector2> outline = stackalloc Vector2[PinOutline.MaxPoints];
        Span<float> inflations = stackalloc float[ShadowRings.MaxRings];
        Span<float> alphas = stackalloc float[ShadowRings.MaxRings];
        var center = PinOutline.HeadCenter(tip, radius);
        var tipDistance = tip.Y - center.Y;
        var drop = new Vector2(0f, current.SpaceExtraSmall * scale * 0.5f);
        var shadow = current.ShadowColor;
        var rings = ShadowRings.Plan(current.SpaceSmall * scale, shadow.A * opacity, inflations, alphas);
        for (var ring = rings - 1; ring >= 0; ring--)
        {
            var ringCount = PinOutline.BuildInflated(outline, center + drop, radius, tipDistance, inflations[ring]);
            drawList.AddConvexPolyFilled(ref MemoryMarshal.GetReference(outline), ringCount, shadow.WithAlpha(alphas[ring]).ToAbgr());
        }

        var count = PinOutline.Build(outline, center, radius, tipDistance);
        drawList.AddConvexPolyFilled(ref MemoryMarshal.GetReference(outline), count, fill.ToAbgr());
        var border = Accessible.BorderThickness(current);
        if (border > 0f)
        {
            drawList.AddPolyline(ref MemoryMarshal.GetReference(outline), count, Accessible.Border(current).MultiplyAlpha(opacity).ToAbgr(),
                ImDrawFlags.Closed, border * scale);
        }

        if (!glyph.IsEmpty)
        {
            TextPaint.Icon(drawList, center, glyph, radius * 2f * GlyphProportion, PinInk(current, fill).MultiplyAlpha(opacity), current);
        }
    }

    private static Color PinInk(Look current, Color fill)
    {
        var dark = current.InkOverLight;
        return Color.ContrastRatio(Color.White, fill) >= Color.ContrastRatio(dark, fill) ? Color.White : dark;
    }

    private static Rect Bounds(ReadOnlySpan<Vector2> points)
    {
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        for (var index = 0; index < points.Length; index++)
        {
            var point = points[index];
            if (float.IsNaN(point.X))
            {
                continue;
            }

            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }

        return min.X <= max.X ? new Rect(min, max) : Rect.Empty;
    }

    private static bool Contains(Rect outer, Rect inner) =>
        inner.Min.X >= outer.Min.X && inner.Min.Y >= outer.Min.Y && inner.Max.X <= outer.Max.X && inner.Max.Y <= outer.Max.Y;

    private static Vector2 Round(Vector2 point) => new(MathF.Round(point.X), MathF.Round(point.Y));
}

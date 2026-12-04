using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Surfaces;

namespace Glasswork.Backend;

// The painter's open tilt. A display list is painted in segments between its embed markers, so the tilt a BeginTilt op
// opens lives across SurfacePainter.Paint calls until its EndTilt; every op inside it is warped right after it is
// painted, with the warp of its depth. A tilt nested in another (an exiting copy inside a tilted node), and every tilt
// painted while a Gw tilt is open, stays flat, because the outer tilt moves those vertices already. A tilt left open
// by a frame that never finished painting is dropped in the next frame.
internal static class SurfaceTilt
{
    private const float SameDepth = 1e-6f;

    private static int openCount;
    private static int openedFrame = -1;
    private static bool warping;
    private static Rect rect;
    private static Corners radius;
    private static Vector2 angles;
    private static float lift;
    private static float parallax;
    private static Color sheen;
    private static Vector2 sheenOffset;
    private static GlassLayer? capturing;
    private static float cachedDepth;
    private static TiltWarp cachedWarp;

    public static TiltMark Mark(ImDrawListPtr drawList)
    {
        if (!warping)
        {
            return default;
        }

        if (openedFrame != ImGui.GetFrameCount())
        {
            Reset();
            return default;
        }

        return new TiltMark(drawList.VtxBuffer.Size, capturing?.TiltCaptureCount ?? 0, true);
    }

    public static void Begin(Rect screenRect, in DrawOp op, GlassLayer? glass)
    {
        var frame = ImGui.GetFrameCount();
        if (openCount > 0 && openedFrame != frame)
        {
            Reset();
        }

        openCount++;
        if (openCount > 1)
        {
            return;
        }

        openedFrame = frame;
        if (Gw.IsTiltOpen)
        {
            return;
        }

        rect = screenRect;
        radius = op.Radius;
        angles = new Vector2(op.StartAngle, op.EndAngle);
        lift = op.Scale > 0f ? op.Scale : 1f;
        parallax = op.Thickness;
        sheen = op.Color;
        sheenOffset = op.Offset;
        warping = !TiltWarp.Rests(angles, lift) && !rect.IsEmpty;
        cachedDepth = 0f;
        cachedWarp = TiltWarp.For(rect, angles, lift, 0f, parallax);
        if (!warping || glass is null || glass.IsCapturingTilt)
        {
            return;
        }

        glass.BeginTiltCapture();
        capturing = glass;
    }

    public static void End(ImDrawListPtr drawList)
    {
        if (openCount == 0)
        {
            return;
        }

        openCount--;
        if (openCount > 0)
        {
            return;
        }

        if (warping && sheen.A > 0f)
        {
            var surface = WarpAt(0f);
            TiltSheen.Draw(drawList, rect, rect.Center + sheenOffset, sheen.A, MathF.Max(radius.Max, 1f), in surface);
        }

        Reset();
    }

    public static void Warp(ImDrawListPtr drawList, in TiltMark mark, float depth)
    {
        if (!mark.Active || !warping)
        {
            return;
        }

        var warp = WarpAt(depth);
        warp.Apply(drawList, mark.Vertices, drawList.VtxBuffer.Size);
        capturing?.WarpTiltCaptures(mark.Glass, capturing.TiltCaptureCount, in warp);
    }

    // A clip inside a moving tilt clips the warped content, so it is widened to the box around its own warped corners
    // instead of slicing the content where the untilted edge was.
    public static Rect Clip(Rect clip, float depth)
    {
        if (!warping)
        {
            return clip;
        }

        var warp = WarpAt(depth);
        var topLeft = warp.Apply(clip.Min);
        var topRight = warp.Apply(new Vector2(clip.Max.X, clip.Min.Y));
        var bottomRight = warp.Apply(clip.Max);
        var bottomLeft = warp.Apply(new Vector2(clip.Min.X, clip.Max.Y));
        var min = Vector2.Min(Vector2.Min(topLeft, topRight), Vector2.Min(bottomRight, bottomLeft));
        var max = Vector2.Max(Vector2.Max(topLeft, topRight), Vector2.Max(bottomRight, bottomLeft));
        return new Rect(min, max);
    }

    private static TiltWarp WarpAt(float depth)
    {
        if (MathF.Abs(depth - cachedDepth) > SameDepth)
        {
            cachedDepth = depth;
            cachedWarp = TiltWarp.For(rect, angles, lift, depth, parallax);
        }

        return cachedWarp;
    }

    private static void Reset()
    {
        capturing?.EndTiltCapture();
        capturing = null;
        warping = false;
        openCount = 0;
    }
}

internal readonly record struct TiltMark(int Vertices, int Glass, bool Active);

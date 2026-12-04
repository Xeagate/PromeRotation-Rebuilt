using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend.Effects;
using Glasswork.Surfaces;

namespace Glasswork.Backend.Surfaces;

/// <summary>
/// Paints a surface's display list into an ImGui draw list in one pass over the ops: fills, borders and shadows
/// through <see cref="Backend.Paint"/>, materials through <see cref="Backend.Paint.Material"/> (so a glass panel inside
/// a surface is real glass when the frame has a layer), text through <see cref="TextPaint"/> with the line breaking
/// the measurer used, icons centred on their ink, images through the draw list's rounded image, arcs as stroked paths,
/// and clips as rectangular clip pushes intersected with the current clip (a rounded clip keeps its corners only on
/// the fills). Every rect is offset by the surface's origin, opacity is already in the colours, and nothing allocates.
/// </summary>
public static class SurfacePainter
{
    // A text whose wrapped height stays under this many lines is one line: painted centred in its box and truncated to its width.
    private const float SingleLineHeightFactor = 1.5f;
    private const float FullTurn = MathF.PI * 2f;

    /// <summary>Paints <paramref name="ops"/>, whose text indexes <paramref name="chars"/>, at <paramref name="origin"/> in screen pixels.</summary>
    public static void Paint(ImDrawListPtr drawList, Vector2 origin, ReadOnlySpan<DrawOp> ops, ReadOnlySpan<char> chars, Look look, GlassLayer? glass, float scale)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (drawList.IsNull)
        {
            return;
        }

        SurfaceFades.Resume(drawList, origin);
        for (var index = 0; index < ops.Length; index++)
        {
            ref readonly var op = ref ops[index];
            var rect = op.Rect.Translate(origin);
            var tiltMark = SurfaceTilt.Mark(drawList);
            switch (op.Kind)
            {
                case DrawOpKind.PushClip:
                    var clip = SurfaceTilt.Clip(rect, op.Depth);
                    drawList.PushClipRect(clip.Min, clip.Max, true);
                    break;
                case DrawOpKind.PopClip:
                    drawList.PopClipRect();
                    break;
                case DrawOpKind.Fill:
                    Backend.Paint.Fill(drawList, rect, op.Radius, op.CornerStyle, op.Color);
                    break;
                case DrawOpKind.Border:
                    Backend.Paint.Stroke(drawList, rect, op.Radius, op.CornerStyle, op.Color, op.Thickness);
                    break;
                case DrawOpKind.Material:
                    Backend.Paint.Material(drawList, rect, op.Radius, op.CornerStyle, in op.Material, look, glass, scale, op.Color.A);
                    break;
                case DrawOpKind.Shadow:
                    Backend.Paint.Shadow(drawList, rect, op.Radius, op.CornerStyle, op.Color, op.Thickness, op.Offset);
                    break;
                case DrawOpKind.Text:
                    PaintText(drawList, rect, in op, chars, look, scale);
                    break;
                case DrawOpKind.Icon:
                    TextPaint.Icon(drawList, rect.Center, chars.Slice(op.TextStart, op.TextLength), op.Thickness * ContentScale(in op), op.Color, look);
                    break;
                case DrawOpKind.Image:
                    PaintImage(drawList, rect, in op);
                    break;
                case DrawOpKind.Arc:
                    PaintArc(drawList, rect, in op);
                    break;
                case DrawOpKind.Glow:
                    PaintGlow(drawList, rect, in op, look, scale);
                    break;
                case DrawOpKind.MeshGradient:
                    Backend.Paint.MeshGradientUnder(drawList, rect, op.Radius, op.CornerStyle, in op.Mesh, op.Time, op.Color.A, look);
                    break;
                case DrawOpKind.Shimmer:
                    PaintShimmer(drawList, rect, in op, origin, look);
                    break;
                case DrawOpKind.BeginFade:
                    SurfaceFades.Begin(drawList, rect, op.Thickness, op.FadeRoom, look, scale);
                    break;
                case DrawOpKind.EndFade:
                    SurfaceFades.End(drawList);
                    break;
                case DrawOpKind.BeginTilt:
                    SurfaceTilt.Begin(rect, in op, glass);
                    break;
                case DrawOpKind.EndTilt:
                    SurfaceTilt.End(drawList);
                    break;
                default:
                    break;
            }

            SurfaceTilt.Warp(drawList, in tiltMark, op.Depth);
        }

        SurfaceFades.Suspend(drawList);
    }

    private static void PaintText(ImDrawListPtr drawList, Rect rect, in DrawOp op, ReadOnlySpan<char> chars, Look look, float scale)
    {
        if (op.TextLength <= 0 || !op.Color.IsVisible || rect.IsEmpty)
        {
            return;
        }

        var text = chars.Slice(op.TextStart, op.TextLength);
        var factor = ContentScale(in op);
        var scaling = factor is 1f ? TextPaint.Scaling.None : new TextPaint.Scaling(rect.Min, factor);
        var box = factor is 1f ? rect : Rect.FromSize(rect.Min, rect.Size / factor);
        var lineHeight = TextPaint.LineHeight(op.Style, look, scale);
        var wrappedHeight = op.MaxLines == 1 ? lineHeight : TextPaint.MeasureWrapped(text, op.Style, look, scale, box.Width, op.MaxLines).Y;
        var clip = SurfaceTilt.Clip(rect, op.Depth);
        if (wrappedHeight < lineHeight * SingleLineHeightFactor)
        {
            TextPaint.DrawInBox(drawList, box, text, op.Style, op.Color, look, scale, op.Align, op.Truncation, scaling, clip);
            return;
        }

        if (op.MaxLines <= 0)
        {
            TextPaint.DrawWrapped(drawList, box, text, op.Style, op.Color, look, scale, op.Align, scaling);
            return;
        }

        drawList.PushClipRect(clip.Min, clip.Max, true);
        if (op.Truncation == TextTruncation.None)
        {
            TextPaint.DrawWrapped(drawList, box, text, op.Style, op.Color, look, scale, op.Align, scaling);
        }
        else
        {
            TextPaint.DrawWrapped(drawList, box, text, op.Style, op.Color, look, scale, VisibleLines(box.Height, lineHeight, op.MaxLines), op.Align, scaling);
        }

        drawList.PopClipRect();
    }

    private static float ContentScale(in DrawOp op) => float.IsFinite(op.Scale) && op.Scale > 0f ? op.Scale : 1f;

    // Snapping a leaf's edges to whole pixels can take up to a pixel off the height its lines were measured at.
    private static int VisibleLines(float height, float lineHeight, int maxLines) =>
        lineHeight > 0f ? Math.Clamp((int)MathF.Floor((height + 1f) / lineHeight), 1, maxLines) : maxLines;

    private static void PaintImage(ImDrawListPtr drawList, Rect rect, in DrawOp op)
    {
        if (op.Texture == 0 || !op.Color.IsVisible || rect.IsEmpty)
        {
            return;
        }

        var texture = new ImTextureID(op.Texture);
        var uvMin = new Vector2(op.Uv.X, op.Uv.Y);
        var uvMax = new Vector2(op.Uv.Z, op.Uv.W);
        var color = op.Color.ToAbgr();
        if (op.Radius.IsZero)
        {
            drawList.AddImage(texture, rect.Min, rect.Max, uvMin, uvMax, color);
            return;
        }

        var radius = op.Radius.Clamped(rect.Size);
        drawList.AddImageRounded(texture, rect.Min, rect.Max, uvMin, uvMax, color, radius.Max, SurfaceGeometry.RoundedCorners(radius));
    }

    // The op's colour, not its glow's, carries the subtree's opacity (and an exiting copy's fade), so it replaces the
    // glow's own; a colour faded to nothing draws nothing rather than falling back to the accent.
    private static void PaintGlow(ImDrawListPtr drawList, Rect rect, in DrawOp op, Look look, float scale)
    {
        if (!op.Color.IsVisible)
        {
            return;
        }

        var glow = op.Glow;
        glow.Color = op.Color;
        Backend.Paint.GlowUnder(drawList, rect, op.Radius, op.CornerStyle, in glow, scale, op.Time, look);
    }

    private static void PaintArc(ImDrawListPtr drawList, Rect rect, in DrawOp op)
    {
        if (!op.Color.IsVisible || op.Thickness <= 0f || rect.IsEmpty || op.StartAngle == op.EndAngle)
        {
            return;
        }

        var radius = SurfaceGeometry.ArcRadius(rect, op.Thickness);
        if (radius <= 0f)
        {
            return;
        }

        var color = op.Color.ToAbgr();
        if (MathF.Abs(op.EndAngle - op.StartAngle) >= FullTurn)
        {
            drawList.AddCircle(rect.Center, radius, color, 0, op.Thickness);
            return;
        }

        var from = SurfaceGeometry.ToImGuiAngle(MathF.Min(op.StartAngle, op.EndAngle));
        var to = SurfaceGeometry.ToImGuiAngle(MathF.Max(op.StartAngle, op.EndAngle));
        drawList.PathClear();
        drawList.PathArcTo(rect.Center, radius, from, to);
        drawList.PathStroke(color, ImDrawFlags.None, op.Thickness);
    }

    private static void PaintShimmer(ImDrawListPtr drawList, Rect rect, in DrawOp op, Vector2 origin, Look look)
    {
        var opacity = op.Color.A;
        var fill = ShimmerInk.Base(look).MultiplyAlpha(opacity);
        if (look.ReduceMotion)
        {
            Backend.Paint.Fill(drawList, rect, op.Radius, op.CornerStyle, fill);
            return;
        }

        var band = ShimmerBand.Across(op.SweepArea.Translate(origin), op.SweepTime);
        Backend.Paint.Shimmer(drawList, rect, op.Radius, op.CornerStyle, fill, ShimmerInk.Highlight(look).MultiplyAlpha(opacity), in band);
    }
}

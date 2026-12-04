using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Effects;
using Glasswork.Glass;

namespace Glasswork.Backend;

// TiltMath.Project of one layer is a projective map of the plane (a turn and a perspective divide), so it is fitted
// once through the four projected corners of the rect and applied to every vertex with a few multiplications and one
// division instead of the trigonometry: the unit square maps to the projected quad (Heckbert's square to quadrilateral).
internal readonly struct TiltWarp
{
    private const float RestAngle = 1e-4f;
    private const float RestLift = 1e-5f;
    private const float DegenerateDeterminant = 1e-9f;

    private readonly Vector2 origin;
    private readonly Vector2 inverseSize;
    private readonly float acrossFromAcross;
    private readonly float acrossFromDown;
    private readonly float acrossOffset;
    private readonly float downFromAcross;
    private readonly float downFromDown;
    private readonly float downOffset;
    private readonly float divisorFromAcross;
    private readonly float divisorFromDown;

    private TiltWarp(Rect rect, Vector2 topLeft, Vector2 topRight, Vector2 bottomRight, Vector2 bottomLeft)
    {
        origin = rect.Min;
        inverseSize = new Vector2(1f / rect.Width, 1f / rect.Height);
        var sumAcross = topLeft.X - topRight.X + bottomRight.X - bottomLeft.X;
        var sumDown = topLeft.Y - topRight.Y + bottomRight.Y - bottomLeft.Y;
        var rightAcross = topRight.X - bottomRight.X;
        var leftAcross = bottomLeft.X - bottomRight.X;
        var rightDown = topRight.Y - bottomRight.Y;
        var leftDown = bottomLeft.Y - bottomRight.Y;
        var determinant = rightAcross * leftDown - leftAcross * rightDown;
        divisorFromAcross = (sumAcross * leftDown - leftAcross * sumDown) / determinant;
        divisorFromDown = (rightAcross * sumDown - sumAcross * rightDown) / determinant;
        acrossFromAcross = topRight.X - topLeft.X + divisorFromAcross * topRight.X;
        acrossFromDown = bottomLeft.X - topLeft.X + divisorFromDown * bottomLeft.X;
        acrossOffset = topLeft.X;
        downFromAcross = topRight.Y - topLeft.Y + divisorFromAcross * topRight.Y;
        downFromDown = bottomLeft.Y - topLeft.Y + divisorFromDown * bottomLeft.Y;
        downOffset = topLeft.Y;
    }

    public bool IsIdentity => !(inverseSize.X > 0f);

    public static bool Rests(Vector2 angles, float lift) =>
        MathF.Abs(angles.X) < RestAngle && MathF.Abs(angles.Y) < RestAngle && MathF.Abs(lift - 1f) < RestLift;

    public static TiltWarp For(Rect rect, Vector2 angles, float lift, float depth, float parallax)
    {
        if (rect.IsEmpty || Rests(angles, lift))
        {
            return default;
        }

        var topLeft = TiltMath.Project(rect.Min, rect, angles, lift, depth, parallax);
        var topRight = TiltMath.Project(new Vector2(rect.Max.X, rect.Min.Y), rect, angles, lift, depth, parallax);
        var bottomRight = TiltMath.Project(rect.Max, rect, angles, lift, depth, parallax);
        var bottomLeft = TiltMath.Project(new Vector2(rect.Min.X, rect.Max.Y), rect, angles, lift, depth, parallax);
        var determinant = (topRight.X - bottomRight.X) * (bottomLeft.Y - bottomRight.Y) - (bottomLeft.X - bottomRight.X) * (topRight.Y - bottomRight.Y);
        if (MathF.Abs(determinant) < DegenerateDeterminant || !float.IsFinite(determinant))
        {
            return default;
        }

        return new TiltWarp(rect, topLeft, topRight, bottomRight, bottomLeft);
    }

    public Vector2 Apply(Vector2 point)
    {
        if (IsIdentity)
        {
            return point;
        }

        var fractionAcross = (point.X - origin.X) * inverseSize.X;
        var fractionDown = (point.Y - origin.Y) * inverseSize.Y;
        var divisor = divisorFromAcross * fractionAcross + divisorFromDown * fractionDown + 1f;
        return new Vector2((acrossFromAcross * fractionAcross + acrossFromDown * fractionDown + acrossOffset) / divisor,
            (downFromAcross * fractionAcross + downFromDown * fractionDown + downOffset) / divisor);
    }

    public void Apply(ImDrawListPtr drawList, int start, int end)
    {
        if (IsIdentity || drawList.IsNull)
        {
            return;
        }

        ref var vertices = ref drawList.VtxBuffer;
        var last = Math.Min(end, vertices.Size);
        for (var index = Math.Max(0, start); index < last; index++)
        {
            ref var vertex = ref vertices.Ref(index);
            vertex.Pos = Apply(vertex.Pos);
        }
    }

    public GlassShape Apply(in GlassShape shape)
    {
        if (IsIdentity)
        {
            return shape;
        }

        var center = shape.Center;
        var half = shape.HalfSize;
        var across = Vector2.Distance(Apply(center + new Vector2(half.X, 0f)), Apply(center - new Vector2(half.X, 0f))) * 0.5f;
        var down = Vector2.Distance(Apply(center + new Vector2(0f, half.Y)), Apply(center - new Vector2(0f, half.Y))) * 0.5f;
        var factor = MathF.Min(half.X > 0f ? across / half.X : 1f, half.Y > 0f ? down / half.Y : 1f);
        return new GlassShape(Apply(center), new Vector2(across, down), shape.Radius * factor, shape.Thickness * factor);
    }
}

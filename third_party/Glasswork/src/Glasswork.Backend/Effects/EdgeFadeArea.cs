using System.Numerics;
using Glasswork.Effects;

namespace Glasswork.Backend.Effects;

internal readonly struct EdgeFadeArea
{
    private readonly float strengthTop;
    private readonly float strengthRight;
    private readonly float strengthBottom;
    private readonly float strengthLeft;

    public EdgeFadeArea(Rect visible, Insets length, Insets room, float ease)
    {
        Visible = visible;
        Length = length;
        strengthTop = Strength(length.Top, room.Top, ease);
        strengthRight = Strength(length.Right, room.Right, ease);
        strengthBottom = Strength(length.Bottom, room.Bottom, ease);
        strengthLeft = Strength(length.Left, room.Left, ease);
    }

    public Rect Visible { get; }

    public Insets Length { get; }

    public bool IsActive => strengthTop > 0f || strengthRight > 0f || strengthBottom > 0f || strengthLeft > 0f;

    public static float Strength(float length, float room, float ease)
    {
        if (!(length > 0f) || !(room > 0f))
        {
            return 0f;
        }

        return ease > 0f ? Easing.SmoothStep(room / ease) : 1f;
    }

    public float Alpha(Vector2 point)
    {
        var alpha = 1f;
        if (strengthTop > 0f || strengthBottom > 0f)
        {
            alpha *= Edge(point.Y, Visible.Min.Y, Visible.Max.Y, Length.Top, strengthTop, true);
            alpha *= Edge(point.Y, Visible.Min.Y, Visible.Max.Y, Length.Bottom, strengthBottom, false);
        }

        if (strengthLeft > 0f || strengthRight > 0f)
        {
            alpha *= Edge(point.X, Visible.Min.X, Visible.Max.X, Length.Left, strengthLeft, true);
            alpha *= Edge(point.X, Visible.Min.X, Visible.Max.X, Length.Right, strengthRight, false);
        }

        return alpha;
    }

    private static float Edge(float position, float start, float end, float length, float strength, bool leading)
    {
        if (strength <= 0f)
        {
            return 1f;
        }

        var faded = leading ? EdgeFadeMath.Alpha(position, start, end, length, 0f) : EdgeFadeMath.Alpha(position, start, end, 0f, length);
        return 1f - strength * (1f - faded);
    }
}

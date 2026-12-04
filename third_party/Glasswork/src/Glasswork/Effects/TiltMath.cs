using System;
using System.Numerics;

namespace Glasswork.Effects;

/// <summary>
/// The geometry of a tilt, pure so it is tested without ImGui. Angles are in degrees, X the pitch (a turn about the
/// horizontal axis, positive bringing the bottom edge toward the viewer) and Y the yaw (a turn about the vertical
/// axis, positive bringing the right edge toward the viewer), so the part of an element under the pointer rises toward
/// it. A point is turned about the element's centre in three dimensions, seen through a fixed perspective, then scaled
/// about the centre by the lift.
/// </summary>
public static class TiltMath
{
    /// <summary>
    /// How far the camera sits in front of each layer, as a multiple of the element's larger side: 900 pixels for a
    /// 300 pixel card, near the 1000 pixel perspective tilting cards on the web use, so the near edge of a 300 pixel
    /// card turned 6 degrees draws about 1.8 percent taller than its centre and the far edge as much shorter: a turn
    /// that reads at a glance without looking bent. Tied to the element's size, the same turn looks the same on an
    /// icon and on a panel, at any UI scale.
    /// </summary>
    public const float CameraDistance = 3f;

    private const float DegreesToRadians = MathF.PI / 180f;

    // The perspective divisor never falls below this share of the camera distance, so a point far outside the
    // element cannot pass behind the camera.
    private const float NearestPlane = 0.1f;

    private static readonly float ReferenceSine = MathF.Sin(TiltSpec.DefaultMaxDegrees * DegreesToRadians);

    /// <summary>
    /// The tilt toward <paramref name="pointer"/>: its offset from the centre of <paramref name="rect"/> as a fraction
    /// of the half size, times <paramref name="maxDegrees"/>, the pitch from the vertical offset and the yaw from the
    /// horizontal one. Zero at the centre, <paramref name="maxDegrees"/> at the edges, and zero when the pointer is
    /// outside the rect or the rect has no area.
    /// </summary>
    public static Vector2 Angles(Rect rect, Vector2 pointer, float maxDegrees)
    {
        if (rect.IsEmpty || !rect.Contains(pointer))
        {
            return Vector2.Zero;
        }

        var offset = (pointer - rect.Center) / (rect.Size * 0.5f);
        return new Vector2(offset.Y * maxDegrees, offset.X * maxDegrees);
    }

    /// <summary>The point of <paramref name="rect"/> that <paramref name="angles"/> turn toward, the inverse of <see cref="Angles"/>: the centre at zero, an edge at <paramref name="maxDegrees"/>. A sheen sits here.</summary>
    public static Vector2 Focus(Rect rect, Vector2 angles, float maxDegrees)
    {
        if (maxDegrees == 0f || !float.IsFinite(maxDegrees))
        {
            return rect.Center;
        }

        var half = rect.Size * 0.5f;
        return rect.Center + new Vector2(angles.Y / maxDegrees * half.X, angles.X / maxDegrees * half.Y);
    }

    /// <summary>
    /// Where <paramref name="point"/>, drawn on a layer of the element at <paramref name="rect"/>, lands after the
    /// turn. The layer sits <paramref name="depth"/> times <paramref name="parallax"/> divided by the sine of
    /// <see cref="TiltSpec.DefaultMaxDegrees"/> in front of the element, so a layer at depth 1 shifts
    /// <paramref name="parallax"/> against a 6 degree turn (and in proportion to the sine at other angles); the point
    /// is turned about the centre by the yaw then the pitch, divided through a camera <see cref="CameraDistance"/>
    /// times the larger side in front of its layer's resting plane (so every layer keeps its drawn size at rest), and
    /// scaled about the centre by <paramref name="lift"/> (zero or less reads as 1). Zero angles leave every layer where
    /// it was drawn, the centre of depth 0 never moves, and a rect without area returns the point unchanged. Lengths
    /// are in the rect's units; pass <paramref name="parallax"/> in them too.
    /// </summary>
    public static Vector2 Project(Vector2 point, Rect rect, Vector2 angles, float lift, float depth, float parallax)
    {
        var side = MathF.Max(rect.Width, rect.Height);
        if (!(side > 0f) || !float.IsFinite(side))
        {
            return point;
        }

        var center = rect.Center;
        var rest = depth * parallax / ReferenceSine;
        var (sinePitch, cosinePitch) = MathF.SinCos(angles.X * DegreesToRadians);
        var (sineYaw, cosineYaw) = MathF.SinCos(angles.Y * DegreesToRadians);
        var across = point.X - center.X;
        var down = point.Y - center.Y;
        var turnedAcross = across * cosineYaw - rest * sineYaw;
        var forward = across * sineYaw + rest * cosineYaw;
        var turnedDown = down * cosinePitch - forward * sinePitch;
        var nearer = down * sinePitch + forward * cosinePitch - rest;
        var camera = CameraDistance * side;
        var perspective = camera / MathF.Max(camera - nearer, camera * NearestPlane);
        var scale = perspective * (lift > 0f ? lift : 1f);
        return new Vector2(center.X + turnedAcross * scale, center.Y + turnedDown * scale);
    }
}

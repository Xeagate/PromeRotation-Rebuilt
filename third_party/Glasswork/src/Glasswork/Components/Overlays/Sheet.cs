using System;
using System.Numerics;
using Glasswork.Layout;
using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>
/// A panel that rises from the bottom edge to one of several detents, fractions of the surface height, behind a dimming
/// scrim. <see cref="Present"/> slides it up from below the edge on the Look's spring, <see cref="Dismiss"/> slides it
/// back down, and changing <see cref="Detent"/> springs its height. Dragging the panel by any part of it that is not
/// itself interactive follows the pointer: between detents the panel resizes, below the lowest detent it translates,
/// above the highest it rubber bands. A release projects the position a quarter of a second ahead along its velocity and
/// settles on the nearest detent, or dismisses when the projection falls below the lowest detent by more than a third of
/// it, so a downward fling and a long drag down both dismiss. The sheet drives two springs of its own rather than
/// <see cref="BoxStyle.Animate"/>, so a drag follows the pointer without a spring's lag and <see cref="Progress"/> reports
/// the exact position. Declare it last so it paints above the rest of the surface; the host dismisses it on Back by
/// calling <see cref="Dismiss"/> when <see cref="Surface.BackRequested"/> is set after <see cref="Surface.End"/>. Once
/// dismissed, the scrim and the panel let the pointer through while they fade and slide out, so what they uncover takes
/// clicks at once.
/// </summary>
public sealed class Sheet
{
    // The grabber is the iOS sheet grabber: 36 by 5 points.
    private const float GrabberWidth = 36f;
    private const float GrabberHeight = 5f;

    // The scrim is black at this opacity once the sheet is fully presented.
    private const float ScrimOpacity = 0.4f;

    // A release looks this far ahead along its velocity when it picks a detent.
    private const float ProjectionSeconds = 0.25f;

    // A release projected below the lowest detent by more than this fraction of it dismisses.
    private const float DismissFraction = 1f / 3f;

    // The pointer's velocity is smoothed over frames by this fraction, as the surface smooths a scroll drag.
    private const float VelocitySmoothing = 0.5f;

    private static readonly BoxStyle GrabberRow = new() { Axis = Axis.Horizontal, Justify = Justify.Center };
    private static readonly BoxStyle ContentColumn = new() { Height = Dimension.Fill() };

    private readonly float[] detents;
    private Spring height;
    private Spring offset;
    private float velocity;
    private float dragVisible;
    private int detent;
    private bool shown;
    private bool entering;
    private bool dragging;

    /// <summary>A sheet with these detents: fractions of the surface height above zero and at most one, ascending, at least one.</summary>
    public Sheet(ReadOnlySpan<float> detents)
    {
        if (detents.IsEmpty)
        {
            throw new ArgumentException("A sheet needs at least one detent.", nameof(detents));
        }

        var copy = new float[detents.Length];
        var previous = 0f;
        for (var index = 0; index < detents.Length; index++)
        {
            var fraction = detents[index];
            if (!(fraction > previous) || fraction > 1f)
            {
                throw new ArgumentException("Detents are fractions of the surface height above zero and at most one, in ascending order.", nameof(detents));
            }

            copy[index] = fraction;
            previous = fraction;
        }

        this.detents = copy;
    }

    /// <summary>True from <see cref="Present"/> until <see cref="Dismiss"/>, a tap outside, or a drag that dismisses; the panel keeps drawing while it slides out.</summary>
    public bool IsPresented { get; private set; }

    /// <summary>The index of the detent the panel rests at or heads for; setting it animates the height. A drag release updates it.</summary>
    public int Detent
    {
        get => detent;
        set
        {
            if ((uint)value >= (uint)detents.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "The detent is an index into the sheet's detents.");
            }

            detent = value;
        }
    }

    /// <summary>0 dismissed to 1 fully presented at the current detent, following the motion and the drag, for callers that dim or shift content behind the sheet.</summary>
    public float Progress { get; private set; }

    /// <summary>Shows the sheet at <paramref name="detent"/>, sliding it up from below the edge, or reverses a dismissal in flight.</summary>
    public void Present(int detent = 0)
    {
        Detent = detent;
        IsPresented = true;
        if (shown)
        {
            return;
        }

        shown = true;
        entering = true;
    }

    /// <summary>Slides the sheet down and out; it stops drawing once it has left.</summary>
    public void Dismiss()
    {
        IsPresented = false;
    }

    /// <summary>Declares the sheet: the scrim, then the panel anchored to the bottom edge with its grabber and the content column; nothing while dismissed.</summary>
    public void Draw(Surface surface, ISheetContent content, in SheetStyle style = default)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(content);
        if (!shown)
        {
            Progress = 0f;
            return;
        }

        var look = surface.Look;
        var surfaceHeight = surface.Size.Y;
        var restHeight = detents[detent] * surfaceHeight;
        if (entering)
        {
            height.SnapTo(restHeight);
            offset.SnapTo(restHeight);
            entering = false;
        }

        if (!dragging)
        {
            Settle(look, surface.DeltaSeconds, restHeight);
            if (!IsPresented && offset.IsResting)
            {
                shown = false;
                Progress = 0f;
                return;
            }
        }

        Progress = restHeight > 0f ? Easing.Clamp01((height.Value - offset.Value) / restHeight) : 0f;
        DrawScrim(surface, in style);
        DrawPanel(surface, content, in style, look, surfaceHeight);
    }

    private void Settle(Look look, float deltaSeconds, float restHeight)
    {
        if (look.ReduceMotion)
        {
            height.Arrive(restHeight);
            offset.Arrive(IsPresented ? 0f : height.Value);
            return;
        }

        var duration = look.Spring.Duration;
        height.Step(restHeight, duration, deltaSeconds);
        offset.Step(IsPresented ? 0f : height.Value, duration, deltaSeconds);
    }

    private void DrawScrim(Surface surface, in SheetStyle style)
    {
        if (!style.DimBackdrop && (!style.TapOutsideDismisses || !IsPresented))
        {
            return;
        }

        var scrim = AbsoluteStyles.Scrim();
        scrim.PassesPointer = !IsPresented;
        if (style.DimBackdrop)
        {
            scrim.Fill = Color.Black.WithAlpha(ScrimOpacity * Progress);
        }

        using (surface.Pressable(scrim, out var outside))
        {
            if (outside.Clicked && style.TapOutsideDismisses)
            {
                Dismiss();
            }
        }
    }

    private void DrawPanel(Surface surface, ISheetContent content, in SheetStyle style, Look look, float surfaceHeight)
    {
        var scale = surface.Scale;
        var panel = AbsoluteStyles.At(Anchor.Bottom);
        panel.Width = Dimension.Fill();
        panel.Height = height.Value / scale;
        panel.Offset = new Vector2(0f, offset.Value / scale);
        panel.Radius = Corners.Top(style.CornerRadius ?? look.RadiusExtraLarge);
        panel.Background = style.Material ?? look.PanelMaterial;
        panel.Clip = true;
        panel.Padding = new Insets(look.SpaceSmall, 0f, 0f, 0f);
        panel.Spacing = look.SpaceSmall;
        panel.Focusable = false;
        panel.FocusScope = IsPresented;
        panel.PassesPointer = !IsPresented;
        using (surface.Pressable(panel, out var grab))
        {
            Drag(in grab, surface, surfaceHeight);
            if (style.Grabber)
            {
                DrawGrabber(surface, look);
            }

            using (surface.Column(ContentColumn))
            {
                content.DrawSheet(surface, this);
            }
        }
    }

    private static void DrawGrabber(Surface surface, Look look)
    {
        using (surface.Row(GrabberRow))
        {
            surface.Decoration(new BoxStyle
            {
                Width = GrabberWidth,
                Height = GrabberHeight,
                Radius = GrabberHeight * 0.5f,
                CornerStyle = CornerStyle.Circular,
                Fill = look.TertiaryLabel,
            });
        }
    }

    private void Drag(in NodeState grab, Surface surface, float surfaceHeight)
    {
        if (grab.Pressed)
        {
            if (!dragging)
            {
                if (grab.DragDelta == Vector2.Zero)
                {
                    return;
                }

                dragging = true;
                dragVisible = height.Value - offset.Value;
                velocity = 0f;
            }

            var movement = grab.DragDelta.Y;
            dragVisible -= movement;
            ApplyDrag(surfaceHeight);
            var deltaSeconds = surface.DeltaSeconds;
            if (deltaSeconds > 0f)
            {
                velocity += (-movement / deltaSeconds - velocity) * VelocitySmoothing;
            }

            return;
        }

        if (!dragging)
        {
            return;
        }

        dragging = false;
        Release(surfaceHeight);
    }

    private void ApplyDrag(float surfaceHeight)
    {
        var lowest = detents[0] * surfaceHeight;
        var highest = detents[^1] * surfaceHeight;
        if (dragVisible >= lowest)
        {
            var visible = dragVisible > highest ? highest + ScrollPhysics.RubberBand(dragVisible - highest, surfaceHeight) : dragVisible;
            height.SnapTo(visible);
            offset.SnapTo(0f);
            return;
        }

        height.SnapTo(lowest);
        offset.SnapTo(lowest - MathF.Max(0f, dragVisible));
    }

    private void Release(float surfaceHeight)
    {
        var visible = height.Value - offset.Value;
        var projected = visible + velocity * ProjectionSeconds;
        var lowest = detents[0] * surfaceHeight;
        if (projected < lowest * (1f - DismissFraction))
        {
            IsPresented = false;
        }
        else
        {
            detent = Nearest(projected / surfaceHeight);
            IsPresented = true;
        }

        if (offset.Value > 0f)
        {
            offset.Launch(-velocity);
        }
        else
        {
            height.Launch(velocity);
        }

        velocity = 0f;
    }

    private int Nearest(float fraction)
    {
        var best = 0;
        var bestDistance = float.PositiveInfinity;
        for (var index = 0; index < detents.Length; index++)
        {
            var distance = MathF.Abs(detents[index] - fraction);
            if (distance >= bestDistance)
            {
                continue;
            }

            bestDistance = distance;
            best = index;
        }

        return best;
    }
}

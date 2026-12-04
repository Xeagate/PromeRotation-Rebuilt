using System;
using Glasswork.Layout;
using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>
/// A stack of screens named by integer routes, drawn into a clipped box that fills its parent. <see cref="Push"/> slides
/// the new screen in from the trailing edge while the screen beneath slides a third of the width toward the leading edge
/// and dims; <see cref="Pop"/> reverses the motion. Both run on the Look's spring duration, and a push or pop that lands
/// mid-transition continues from the current offsets. While either runs, the top screen sits on a backing of the Look's
/// panel material (real glass when the panel is glass), which fades out over the last part of a push so the screen
/// settles onto whatever is behind the stack with no pop, and the screen beneath is clipped to the part the top screen
/// leaves uncovered, so neither its content nor its embedded widgets show through; at rest neither is drawn. Every screen is declared under <c>Key(route)</c> through the same
/// call sites whether it is entering, leaving or resting, so its scroll offsets, springs and focus survive the trip. The
/// stack holds at most <see cref="Capacity"/> routes; the host decides what Back means by calling <see cref="Pop"/> when
/// <see cref="Surface.BackRequested"/> is set after <see cref="Surface.End"/>.
/// </summary>
public sealed class NavigationStack
{
    /// <summary>How many routes the stack holds, the root included; <see cref="Push"/> throws past it.</summary>
    public const int Capacity = 16;

    // The outgoing screen parks a third of the width toward the leading edge, the iOS proportion.
    private const float UnderSlide = 1f / 3f;

    // The outgoing screen dims under the Look's background at this opacity.
    private const float DimOpacity = 0.1f;

    // One full width beyond the trailing edge: where an entering screen starts and a leaving screen ends.
    private const float TrailingEdge = 1f;

    // Where in a push the top screen's backing starts to fade, so the push ends on the body with no pop.
    private const float BackingFadeFrom = 0.6f;

    // The narrowest clip the screen beneath keeps, so its slide row's width stays finite as the top screen closes over it.
    private const float MinimumVisibleShare = 1e-3f;

    private static readonly BoxStyle ScreenStyle = new() { Width = Dimension.Fraction(1f), Height = Dimension.Fill() };

    private readonly int[] routes = new int[Capacity];
    private int depth;
    private int overRoute;
    private int underRoute = -1;
    private float overOffset;
    private float underOffset;
    private float underDim;
    private float overStart;
    private float underStart;
    private float dimStart;
    private float overTarget;
    private float underTarget;
    private float dimTarget;
    private float elapsed;
    private float progress;
    private bool transitioning;
    private bool pushing;
    private bool turnedBack;

    /// <summary>A stack showing <paramref name="rootRoute"/>, which <see cref="Pop"/> never removes.</summary>
    public NavigationStack(int rootRoute)
    {
        routes[0] = rootRoute;
        depth = 1;
        overRoute = rootRoute;
    }

    /// <summary>How many routes are on the stack, the root included.</summary>
    public int Depth => depth;

    /// <summary>The route on top: the screen the user is on, or is arriving at.</summary>
    public int Top => routes[depth - 1];

    /// <summary>True while a push or pop still moves either screen.</summary>
    public bool IsTransitioning => transitioning;

    /// <summary>Puts <paramref name="route"/> on top and slides it in from the trailing edge; throws when the stack already holds <see cref="Capacity"/> routes.</summary>
    public void Push(int route)
    {
        if (depth == Capacity)
        {
            throw new InvalidOperationException($"The navigation stack holds at most {Capacity} routes.");
        }

        var beneath = routes[depth - 1];
        routes[depth++] = route;
        Begin(route, OffsetOf(route, TrailingEdge), beneath, OffsetOf(beneath, 0f), DimOf(beneath, 0f), pushing: true);
    }

    /// <summary>Removes the top route and slides it out to the trailing edge while the screen beneath returns; false at the root.</summary>
    public bool Pop()
    {
        if (depth <= 1)
        {
            return false;
        }

        var leaving = routes[--depth];
        BeginReturn(leaving, routes[depth - 1]);
        return true;
    }

    /// <summary>Removes every route above the root in one transition.</summary>
    public void PopToRoot()
    {
        if (depth <= 1)
        {
            return;
        }

        var leaving = routes[depth - 1];
        depth = 1;
        BeginReturn(leaving, routes[0]);
    }

    /// <summary>Declares the stack: a clipped box that fills its parent (the style's own layout dimensions are replaced), holding the current screen and, while a transition runs, the one it moves against.</summary>
    public void Draw(Surface surface, INavigationScreens screens, in BoxStyle style = default)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(screens);
        if (turnedBack)
        {
            turnedBack = false;
            surface.ReverseFlights();
        }

        Advance(surface);
        var container = style;
        container.Width = Dimension.Fill();
        container.Height = Dimension.Fill();
        container.Clip = true;
        using (surface.Overlay(container))
        {
            if (transitioning)
            {
                DrawScreen(surface, screens, underRoute, underOffset, underDim, 0f, overOffset);
            }

            DrawScreen(surface, screens, overRoute, overOffset, 0f, BackingOpacity(), 1f);
        }
    }

    private float BackingOpacity()
    {
        if (!transitioning)
        {
            return 0f;
        }

        return pushing ? 1f - Easing.SmoothStep(Easing.Segment(progress, BackingFadeFrom, 1f)) : 1f;
    }

    private void BeginReturn(int leaving, int returning)
    {
        Begin(leaving, OffsetOf(leaving, 0f), returning, OffsetOf(returning, -UnderSlide), DimOf(returning, 1f), pushing: false);
    }

    // A push or pop that lands while another still runs keeps both screens declared, so a matched element in flight
    // between them is handed back to its partner instead of finishing the old trip.
    private void Begin(int over, float overFrom, int under, float underFrom, float dimFrom, bool pushing)
    {
        turnedBack |= transitioning;
        overRoute = over;
        underRoute = under;
        overStart = overFrom;
        overOffset = overFrom;
        underStart = underFrom;
        underOffset = underFrom;
        dimStart = dimFrom;
        underDim = dimFrom;
        overTarget = pushing ? 0f : TrailingEdge;
        underTarget = pushing ? -UnderSlide : 0f;
        dimTarget = pushing ? 1f : 0f;
        elapsed = 0f;
        progress = 0f;
        transitioning = true;
        this.pushing = pushing;
    }

    private float OffsetOf(int route, float resting)
    {
        if (!transitioning)
        {
            return resting;
        }

        if (route == overRoute)
        {
            return overOffset;
        }

        return route == underRoute ? underOffset : resting;
    }

    private float DimOf(int route, float resting) => transitioning && route == underRoute ? underDim : resting;

    private void Advance(Surface surface)
    {
        if (!transitioning)
        {
            return;
        }

        var look = surface.Look;
        elapsed += surface.DeltaSeconds;
        progress = look.ReduceMotion ? 1f : TransitionMath.Progress(elapsed, look.Spring.Duration);
        overOffset = Easing.Lerp(overStart, overTarget, progress);
        underOffset = Easing.Lerp(underStart, underTarget, progress);
        underDim = Easing.Lerp(dimStart, dimTarget, progress);
        if (progress < 1f)
        {
            return;
        }

        transitioning = false;
        overRoute = routes[depth - 1];
        underRoute = -1;
        overOffset = 0f;
        underOffset = 0f;
        underDim = 0f;
    }

    private static void DrawScreen(Surface surface, INavigationScreens screens, int route, float offset, float dim, float backing, float visible)
    {
        var window = AbsoluteStyles.Filling(Anchor.TopLeading);
        var slide = AbsoluteStyles.Filling(Anchor.TopLeading);
        if (visible < 1f)
        {
            var share = MathF.Max(visible, MinimumVisibleShare);
            window.Width = Dimension.Fraction(share);
            window.Clip = true;
            slide.Width = Dimension.Fraction(1f / share);
        }

        slide.Axis = Axis.Horizontal;
        slide.Justify = offset < 0f ? Justify.End : Justify.Start;
        using (surface.Key(route))
        using (surface.Box(window))
        using (surface.Row(slide))
        {
            if (offset > 0f)
            {
                surface.Decoration(new BoxStyle { Width = Dimension.Fraction(offset) });
            }

            using (surface.Overlay(ScreenStyle))
            {
                if (backing > 0f)
                {
                    var cover = AbsoluteStyles.Filling(Anchor.TopLeading);
                    cover.Background = surface.Look.PanelMaterial;
                    cover.Opacity = backing;
                    surface.Decoration(cover);
                }

                using (surface.Box(AbsoluteStyles.Filling(Anchor.TopLeading)))
                {
                    screens.DrawScreen(surface, route);
                }

                if (dim > 0f)
                {
                    var veil = AbsoluteStyles.Filling(Anchor.TopLeading);
                    veil.Fill = surface.Look.Background.WithAlpha(DimOpacity * dim);
                    surface.Decoration(veil);
                }
            }

            if (offset < 0f)
            {
                surface.Decoration(new BoxStyle { Width = Dimension.Fraction(-offset) });
            }
        }
    }
}

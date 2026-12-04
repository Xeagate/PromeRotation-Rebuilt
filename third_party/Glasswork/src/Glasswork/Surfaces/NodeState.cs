using System.Numerics;

namespace Glasswork.Surfaces;

/// <summary>What a pressable reports during declaration: the interaction <see cref="Surface.End"/> resolved last frame.</summary>
public readonly struct NodeState
{
    internal NodeState(bool hovered, bool pressed, bool clicked, bool secondaryClicked, bool focused, bool showsFocusRing,
        float pressAmount, float hoverAmount, Vector2 dragDelta, Vector2 wheel)
    {
        Hovered = hovered;
        Pressed = pressed;
        Clicked = clicked;
        SecondaryClicked = secondaryClicked;
        Focused = focused;
        ShowsFocusRing = showsFocusRing;
        PressAmount = pressAmount;
        HoverAmount = hoverAmount;
        DragDelta = dragDelta;
        Wheel = wheel;
    }

    /// <summary>The pointer is over the node and nothing above it in the surface is hit.</summary>
    public bool Hovered { get; }

    /// <summary>The primary button went down on the node and is still held.</summary>
    public bool Pressed { get; }

    /// <summary>The button was released on the node this frame after pressing on it, without the drag slop exceeded, or <see cref="NavKeys.Activate"/> arrived while it was focused.</summary>
    public bool Clicked { get; }

    /// <summary>The secondary button was released over the node this frame.</summary>
    public bool SecondaryClicked { get; }

    /// <summary>The node holds keyboard focus.</summary>
    public bool Focused { get; }

    /// <summary>Focused while keyboard navigation is visible, so the focus ring draws.</summary>
    public bool ShowsFocusRing { get; }

    /// <summary>0 at rest to 1 pressed, on the Look's fast spring.</summary>
    public float PressAmount { get; }

    /// <summary>0 at rest to 1 hovered, on the Look's spring.</summary>
    public float HoverAmount { get; }

    /// <summary>This frame's pointer movement while pressed and past the drag slop, in pixels.</summary>
    public Vector2 DragDelta { get; }

    /// <summary>The wheel delivered to the node this frame, in notches: the hovered pressable receives an axis only when no scroll container above the hit point can still move that way, so a pressable inside a scroll receives it once the scroll rests at that edge.</summary>
    public Vector2 Wheel { get; }
}

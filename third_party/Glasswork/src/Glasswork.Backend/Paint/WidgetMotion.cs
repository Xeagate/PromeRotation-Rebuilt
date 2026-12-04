namespace Glasswork.Backend;

/// <summary>
/// The motion a widget keeps between frames: a press spring, a hover spring, one free spring for its own value, and
/// the frame it was last fetched. A new entry rests at zero on an instant spec until the widget retargets its springs
/// with the Look's.
/// </summary>
public struct WidgetMotion
{
    /// <summary>Zero at rest, one while pressed.</summary>
    public SpringValue Press;

    /// <summary>Zero while the pointer is away, one while it hovers.</summary>
    public SpringValue Hover;

    /// <summary>A spring for the widget's own value: a knob position, a selected segment, a shown fraction.</summary>
    public SpringValue Value;

    /// <summary>The frame index the widget last fetched this entry; <see cref="WidgetStore.Sweep"/> evicts by it.</summary>
    public int LastFrame;

    /// <summary>True when every spring sits on its target, so the widget has nothing left to animate.</summary>
    public readonly bool IsSettled => Press.IsSettled && Hover.IsSettled && Value.IsSettled;
}

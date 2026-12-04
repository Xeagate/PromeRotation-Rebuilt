using System;
using System.Numerics;
using Glasswork.Layout;

namespace Glasswork.Surfaces;

[Flags]
internal enum SlotFlags
{
    None = 0,
    Created = 1,
    Entering = 2,
    Exiting = 4,
    Hovered = 8,
    Pressed = 16,
    Clicked = 32,
    SecondaryClicked = 64,
    Flying = 128,
    Matched = 256,
    HoldsDrag = 512,
    Raised = 1024,
    ResizesHorizontally = 2048,
    ResizesVertically = 4096,
    PointerCovered = 8192,
}

internal enum ScrollMode
{
    Idle = 0,
    Dragging = 1,
    Coasting = 2,
    Springing = 3,
}

internal struct SlotState
{
    public const SlotFlags FrameFlags = SlotFlags.Hovered | SlotFlags.Pressed | SlotFlags.Clicked | SlotFlags.SecondaryClicked;

    public const SlotFlags DeclarationFlags = SlotFlags.HoldsDrag | SlotFlags.Raised | SlotFlags.ResizesHorizontally | SlotFlags.ResizesVertically;

    public ulong Key;
    public NodeKind Kind;
    public SlotFlags Flags;
    public int Parent;
    public int Node;
    public int DeclaredFrame;

    public Rect LastRect;
    public Rect LastClip;
    public int LastOpStart;
    public int LastOpCount;

    public SpringValue X;
    public SpringValue Y;
    public SpringValue Width;
    public SpringValue Height;
    public SpringValue Press;
    public SpringValue Hover;
    public SpringValue Indicator;

    public TransitionKind Transition;
    public float TransitionSeconds;
    public float TransitionTime;
    public float BakedScale;
    public float BakedOpacity;
    public Vector2 BakedOffset;
    public Vector2 BakedCenter;
    public Rect FrozenRect;
    public int FrozenOpStart;
    public int FrozenOpCount;
    public int FrozenCharStart;
    public int FrozenCharCount;

    public Axis ScrollAxis;
    public ScrollMode ScrollMode;
    public float ScrollRaw;
    public float ScrollApplied;
    public float ScrollSpeed;
    public float ScrollSnap;
    public float ScrollContent;
    public float ScrollViewport;
    public float WheelNotches;
    public ScrollSpring ScrollSpring;

    public float Value;
    public Vector2 DragDelta;
    public Vector2 Wheel;

    public SpringValue TiltPitch;
    public SpringValue TiltYaw;
    public SpringValue TiltHover;

    public ulong Match;
    public Corners LastRadius;
    public float LastOpacity;

    public readonly bool Has(SlotFlags flag) => (Flags & flag) != 0;

    public readonly float ScrollMax => MathF.Max(0f, ScrollContent - ScrollViewport);
}

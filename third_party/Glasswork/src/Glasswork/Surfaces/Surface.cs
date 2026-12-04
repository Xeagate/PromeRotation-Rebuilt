using System;
using System.Numerics;
using Glasswork.Layout;

namespace Glasswork.Surfaces;

/// <summary>
/// The retained tree behind a declarative surface. A plugin declares the tree every frame between <see cref="Begin"/>
/// and <see cref="End"/>, the way it calls its UI library; identity comes from the call site under the parent's key,
/// so the surface remembers scroll offsets, springs, focus and press state between frames without string ids.
/// <see cref="End"/> lays the tree out, animates it, routes the frame's input and emits the <see cref="DisplayList"/>
/// a backend paints. Once warm, a frame allocates nothing: nodes live in arrays that grow by doubling, text in a char
/// arena, keys in an open-addressing table.
/// </summary>
public sealed partial class Surface
{
    /// <summary>How far a pressed pointer may travel before the press stops being a click and may become a drag, in logical pixels.</summary>
    public const float DragSlop = 8f;

    /// <summary>How far slide transitions travel, in logical pixels.</summary>
    public const float SlideDistance = 24f;

    private const float MaxDeltaSeconds = 0.1f;
    private const int MinimumCapacity = 16;
    private const int ScopeCapacity = 32;
    private const int CharsPerNode = 16;
    private const int OpsPerNode = 4;

    private readonly SlotTable slots;
    private readonly OrdinalCounter ordinals;
    private readonly FrozenArena frozen = new();

    private int[] parents;
    private int[] firstChildren;
    private int[] lastChildren;
    private int[] nextSiblings;
    private int[] nodeSlots;
    private ulong[] nodeKeys;
    private NodeKind[] kinds;
    private BoxStyle[] styles;
    private LayoutStyle[] layoutStyles;
    private bool[] leafFlags;
    private LeafRecord[] leaves;
    private Rect[] rects;
    private Vector2[] contentSizes;
    private Vector2[] scrollOffsets;
    private Rect[] animatedRects;
    private Rect[] finalRects;
    private Rect[] clips;
    private NodeTransform[] transforms;
    private int[] focusables;
    private int nodeCount;
    private int focusableCount;
    private int focusScopeNode = -1;

    private ScopeEntry[] scopes;
    private int scopeDepth;

    private char[] chars;
    private char[] previousChars;
    private int charCount;
    private int previousCharCount;

    private DrawOp[] ops;
    private int opCount;

    private ILeafMeasurer measurer = EmptyMeasurer.Instance;
    private SurfaceInput input;
    private bool wheelTurnsHorizontally;
    private bool wheelTurnsVertically = true;
    private bool open;
    private bool begun;
    private int previousFrame;
    private int stamp;
    private int exitingCount;

    /// <summary>A surface with room for <paramref name="initialCapacity"/> nodes before its arrays first grow.</summary>
    public Surface(int initialCapacity = 256)
    {
        var capacity = Math.Max(MinimumCapacity, initialCapacity);
        slots = new SlotTable(capacity);
        ordinals = new OrdinalCounter(capacity);
        parents = new int[capacity];
        firstChildren = new int[capacity];
        lastChildren = new int[capacity];
        nextSiblings = new int[capacity];
        nodeSlots = new int[capacity];
        nodeKeys = new ulong[capacity];
        kinds = new NodeKind[capacity];
        styles = new BoxStyle[capacity];
        layoutStyles = new LayoutStyle[capacity];
        leafFlags = new bool[capacity];
        leaves = new LeafRecord[capacity];
        rects = new Rect[capacity];
        contentSizes = new Vector2[capacity];
        scrollOffsets = new Vector2[capacity];
        animatedRects = new Rect[capacity];
        finalRects = new Rect[capacity];
        clips = new Rect[capacity];
        transforms = new NodeTransform[capacity];
        focusables = new int[capacity];
        scopes = new ScopeEntry[ScopeCapacity];
        chars = new char[capacity * CharsPerNode];
        previousChars = new char[capacity * CharsPerNode];
        ops = new DrawOp[capacity * OpsPerNode];
    }

    /// <summary>The paint instructions of the last <see cref="End"/>, in paint order; valid until the next <see cref="Begin"/>.</summary>
    public ReadOnlySpan<DrawOp> DisplayList => new(ops, 0, opCount);

    /// <summary>The text the ops and leaves index into; valid until the next <see cref="Begin"/>, and readable by the measurer during <see cref="End"/>.</summary>
    public ReadOnlySpan<char> Chars => new(chars, 0, charCount);

    /// <summary>The surface size in pixels, as given to <see cref="Begin"/>.</summary>
    public Vector2 Size { get; private set; }

    /// <summary>The pointer this frame in surface pixels, as given to <see cref="Begin"/>; meaningful while the pointer is inside the surface or a press or drag captures it, for components that zoom or position about it.</summary>
    public Vector2 Pointer => input.Pointer;

    /// <summary>What the root's content wanted after the last <see cref="End"/>, in pixels, for hosts that size a window to its content; the root itself always takes <see cref="Size"/>.</summary>
    public Vector2 ContentSize { get; private set; }

    /// <summary>After <see cref="End"/>: something interactive or scrollable is under the pointer, or the surface captures it.</summary>
    public bool WantsPointer { get; private set; }

    /// <summary>
    /// After <see cref="End"/>: a wheel turned over the surface now would be used inside it, so a host claims the wheel
    /// from its window: a scroll container under the pointer has room to move on the axis the wheel last turned on
    /// (vertical until a wheel turns otherwise), or this frame's wheel reached the node under the pointer as
    /// <see cref="NodeState.Wheel"/>. A pressable that does nothing with the wheel leaves it to the window.
    /// </summary>
    public bool WantsWheel { get; private set; }

    /// <summary>A press or a drag is in progress, so the host keeps its item active.</summary>
    public bool IsCapturing => phase != PointerPhase.Idle;

    /// <summary><see cref="NavKeys.Back"/> arrived with no keyboard focus to clear (a focus the pointer set, or one on a node not declared this frame, does not count), resolved at <see cref="End"/> and readable through the next frame's declaration, so a navigation stack or a sheet can act on it while it draws.</summary>
    public bool BackRequested { get; private set; }

    /// <summary>The nodes declared this frame, exiting nodes included.</summary>
    public int NodeCount => nodeCount + exitingCount;

    /// <summary>The slots held for retained state, values and exiting nodes included; a leak test watches it.</summary>
    public int RetainedCount => slots.Count;

    /// <summary>The Look the frame was begun with.</summary>
    public Look Look { get; private set; } = Look.NeutralDark();

    /// <summary>Pixels per logical unit this frame.</summary>
    public float Scale { get; private set; } = 1f;

    /// <summary>The frame's time step in seconds, clamped so a stall never teleports motion.</summary>
    public float DeltaSeconds { get; private set; }

    /// <summary>
    /// Seconds this surface has run, the sum of every frame's <see cref="DeltaSeconds"/>: the clock ambient effects read
    /// (a shimmer's sweep, a mesh gradient's drift, a glow's pulse), so they stand still while the surface goes undrawn
    /// and run at the same pace in the Preview's fixed steps as in the game.
    /// </summary>
    public double Time { get; private set; }

    /// <summary>The host's frame index, as given to <see cref="Begin"/>.</summary>
    public int Frame { get; private set; }

    /// <summary>How many <see cref="Embed"/> leaves this frame has declared so far; after <see cref="End"/>, the number of <see cref="DrawOpKind.EmbedSlot"/> markers in the display list, which come in the same order.</summary>
    public int EmbedCount { get; private set; }

    /// <summary>The clip, in surface pixels, that the most recently declared <see cref="Embed"/> leaf sat under in last frame's display list; empty before that leaf was first drawn.</summary>
    public Rect LastEmbedClip { get; private set; }

    /// <summary>
    /// Whether, at last frame's <see cref="End"/>, the pointer sat over the visible part of the most recently declared
    /// <see cref="Embed"/> leaf while a node declared after it was the one hit there, as a sheet's scrim or a popover's card
    /// over an embedded field is; false before that leaf was first drawn. A host keeps the embedded item from the pointer
    /// while it is set, so the item takes neither the hover nor the click meant for the node above it.
    /// </summary>
    public bool LastEmbedCovered { get; private set; }

    /// <summary>
    /// Starts a frame: resets the declarations, keeps the retained state, and opens the root column proposed <paramref name="sizePixels"/>.
    /// A <paramref name="frame"/> that is neither the previous one nor the next means the surface went undrawn in between,
    /// so a press or drag in progress is abandoned without a click. A frame that never reached <see cref="End"/>, because
    /// its declaration threw, is abandoned here: what it declared is dropped, the nodes it created are released, and
    /// <see cref="BackRequested"/> is cleared since that frame saw it, so one failing frame never wedges the surface.
    /// </summary>
    public void Begin(Vector2 sizePixels, float scale, in SurfaceInput input, Look look, ILeafMeasurer measurer, float deltaSeconds, int frame)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(measurer);
        if (!float.IsFinite(scale) || scale <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(scale), scale, "The scale must be a positive number of pixels per logical unit.");
        }

        // Exiting nodes freeze from the display list, which still indexes the chars of the last frame that reached End,
        // so an abandoned frame's chars are overwritten rather than swapped in as the previous frame's.
        if (open)
        {
            AbandonFrame();
        }
        else
        {
            (chars, previousChars) = (previousChars, chars);
            previousCharCount = charCount;
        }

        if (begun && frame != previousFrame && frame != previousFrame + 1)
        {
            AbandonPointer(input.PrimaryDown);
        }

        begun = true;
        previousFrame = frame;
        open = true;
        stamp = frame > stamp ? frame : stamp + 1;
        Size = sizePixels;
        Scale = scale;
        Look = look;
        DeltaSeconds = float.IsFinite(deltaSeconds) ? Math.Clamp(deltaSeconds, 0f, MaxDeltaSeconds) : 0f;
        Time += DeltaSeconds;
        Frame = frame;
        this.input = input;
        this.measurer = measurer;
        nodeCount = 0;
        focusableCount = 0;
        focusScopeNode = -1;
        scopeDepth = 0;
        EmbedCount = 0;
        LastEmbedClip = Rect.Empty;
        LastEmbedCovered = false;
        ordinals.Reset();
        charCount = 0;
        DeclareRoot();
    }

    /// <summary>Resolves the frame: sweeps the nodes that went away, lays the tree out, animates it, routes input and emits the display list.</summary>
    public void End()
    {
        BackRequested = false;
        if (!open)
        {
            throw new InvalidOperationException("End was called without a matching Begin.");
        }

        try
        {
            if (scopeDepth != 1)
            {
                var unclosed = scopes[scopeDepth - 1];
                throw new InvalidOperationException($"The scope opened at {unclosed.File}:{unclosed.Line} was not closed before End.");
            }

            scopeDepth = 0;
            SweepSlots();
            PrepareScrollOffsets();
            FlexLayout.Solve(layoutStyles.AsSpan(0, nodeCount), leafFlags.AsSpan(0, nodeCount), firstChildren.AsSpan(0, nodeCount), nextSiblings.AsSpan(0, nodeCount),
                0, Size, Scale, measurer, scrollOffsets.AsSpan(0, nodeCount), rects.AsSpan(0, nodeCount), contentSizes.AsSpan(0, nodeCount));
            ResolveMotion();
            ResolveInput();
            MarkCoveredEmbeds();
            ResolveWheelClaim();
            Emit();
            ContentSize = contentSizes[0];
        }
        finally
        {
            open = false;
        }
    }

    private void AbandonFrame()
    {
        BackRequested = false;
        var highWater = slots.HighWater;
        for (var slot = 0; slot < highWater; slot++)
        {
            if (!slots.IsLive(slot))
            {
                continue;
            }

            ref var state = ref slots[slot];
            if (state.DeclaredFrame == stamp && state.Has(SlotFlags.Created))
            {
                slots.Release(slot);
            }
        }
    }

    private void ResolveWheelClaim()
    {
        var wheel = input.Wheel;
        if (wheel != Vector2.Zero)
        {
            wheelTurnsHorizontally = wheel.X != 0f;
            wheelTurnsVertically = wheel.Y != 0f;
        }

        WantsWheel = input.PointerInside && UsesWheelAt(HitTest(input.Pointer));
    }

    private bool UsesWheelAt(int hit)
    {
        for (var node = hit; node >= 0; node = parents[node])
        {
            ref var state = ref slots[nodeSlots[node]];
            if (state.Wheel != Vector2.Zero)
            {
                return true;
            }

            if (kinds[node] == NodeKind.Scroll && state.ScrollMax > 0f && (state.ScrollAxis == Axis.Horizontal ? wheelTurnsHorizontally : wheelTurnsVertically))
            {
                return true;
            }
        }

        return false;
    }

    internal void CloseScope(int depth)
    {
        if (!open)
        {
            throw new InvalidOperationException("A scope was disposed after End; close every scope inside the frame that opened it.");
        }

        if (scopeDepth == depth)
        {
            scopeDepth--;
            return;
        }

        if (scopeDepth > depth)
        {
            var inner = scopes[scopeDepth - 1];
            throw new InvalidOperationException($"The scope opened at {inner.File}:{inner.Line} is still open; close it before closing its parent.");
        }

        throw new InvalidOperationException("A scope was closed twice.");
    }

    private int PushScope(ulong key, int node, string file, int line)
    {
        if (scopeDepth == scopes.Length)
        {
            Array.Resize(ref scopes, scopes.Length * 2);
        }

        scopes[scopeDepth] = new ScopeEntry(key, node, file, line);
        scopeDepth++;
        return scopeDepth;
    }

    private void EnsureOpen(string file, int line)
    {
        if (open)
        {
            return;
        }

        throw new InvalidOperationException($"Declare between Begin and End; the call at {file}:{line} came outside a frame.");
    }

    private void EnsureNodeCapacity()
    {
        if (nodeCount < parents.Length)
        {
            return;
        }

        var capacity = parents.Length * 2;
        Array.Resize(ref parents, capacity);
        Array.Resize(ref firstChildren, capacity);
        Array.Resize(ref lastChildren, capacity);
        Array.Resize(ref nextSiblings, capacity);
        Array.Resize(ref nodeSlots, capacity);
        Array.Resize(ref nodeKeys, capacity);
        Array.Resize(ref kinds, capacity);
        Array.Resize(ref styles, capacity);
        Array.Resize(ref layoutStyles, capacity);
        Array.Resize(ref leafFlags, capacity);
        Array.Resize(ref leaves, capacity);
        Array.Resize(ref rects, capacity);
        Array.Resize(ref contentSizes, capacity);
        Array.Resize(ref scrollOffsets, capacity);
        Array.Resize(ref animatedRects, capacity);
        Array.Resize(ref finalRects, capacity);
        Array.Resize(ref clips, capacity);
        Array.Resize(ref transforms, capacity);
        Array.Resize(ref focusables, capacity);
    }

    private int AppendChars(ReadOnlySpan<char> text)
    {
        var required = charCount + text.Length;
        if (required > chars.Length)
        {
            var length = chars.Length;
            while (length < required)
            {
                length *= 2;
            }

            Array.Resize(ref chars, length);
        }

        text.CopyTo(chars.AsSpan(charCount));
        var start = charCount;
        charCount = required;
        return start;
    }
}

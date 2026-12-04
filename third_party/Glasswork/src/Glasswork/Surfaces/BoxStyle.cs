using System.Numerics;
using Glasswork.Effects;
using Glasswork.Layout;

namespace Glasswork.Surfaces;

/// <summary>What a node declares: its layout, its decoration and its behaviour. Lengths are logical; the surface scales them. A <c>default</c> style is a usable one: its layout reads as <see cref="LayoutStyle.Default"/> until something sets it.</summary>
public struct BoxStyle
{
    private LayoutStyle layout;
    private bool layoutSet;
    private float transparency;
    private bool focusable;
    private bool focusableSet;

    /// <summary>A material drawn behind the children; none by default.</summary>
    public MaterialSpec Background;

    /// <summary>A flat fill behind the children, drawn before the material when both are set; transparent by default.</summary>
    public Color Fill;

    /// <summary>The corner radii of the fill, material, border and clip.</summary>
    public Corners Radius;

    /// <summary>The corner curve, or null for the Look's.</summary>
    public CornerStyle? CornerStyle;

    /// <summary>The border colour; transparent by default.</summary>
    public Color Border;

    /// <summary>The border width; nothing is stroked at zero.</summary>
    public float BorderWidth;

    /// <summary>The shadow colour; transparent by default.</summary>
    public Color Shadow;

    /// <summary>How far the shadow blurs.</summary>
    public float ShadowBlur;

    /// <summary>How far the shadow is displaced.</summary>
    public Vector2 ShadowOffset;

    /// <summary>Clip the children to the node's box; scroll containers always clip.</summary>
    public bool Clip;

    /// <summary>
    /// While this node is declared, keyboard focus traversal and <see cref="NavKeys.Activate"/> reach only the focusable
    /// nodes inside it; when several are declared, the last one declared wins. A sheet's panel and a popover's card set it,
    /// so the keyboard cannot reach what lies behind their scrim.
    /// </summary>
    public bool FocusScope;

    /// <summary>The pointer passes through the node and everything declared inside it to what lies below: a dismissed sheet sets it while it slides out, so what it uncovers takes clicks at once.</summary>
    internal bool PassesPointer;

    /// <summary>When set, position and size changes spring from the previous frame's rect on this spec instead of jumping.</summary>
    public SpringSpec? Animate;

    /// <summary>How the node enters when first declared and exits when no longer declared.</summary>
    public TransitionKind Transition;

    /// <summary>How long the transition lasts; zero takes the duration of the Look's spring.</summary>
    public float TransitionSeconds;

    /// <summary>A scroll container settles on a multiple of this logical length after a drag or a fling; zero turns snapping off.</summary>
    public float ScrollSnap;

    /// <summary>
    /// On a scroll container: content within this many logical units of an edge fades out while there is more to
    /// scroll past that edge, easing in over the first few pixels of scroll; zero, the default, fades nothing. The
    /// content is painted between <see cref="DrawOpKind.BeginFade"/> and <see cref="DrawOpKind.EndFade"/> ops, which
    /// scale its vertex alpha, so glass inside the scroll does not fade and should not sit at its edges.
    /// </summary>
    public float EdgeFade;

    /// <summary>
    /// A coloured glow behind the node, painted as a <see cref="DrawOpKind.Glow"/> op after its shadow and before its
    /// background, around its rect and corners, pulsing on <see cref="Surface.Time"/>; an intensity of 0, the default,
    /// draws none. Skipped under the Look's <c>IncreaseContrast</c>, steady under its <c>ReduceMotion</c>.
    /// </summary>
    public GlowSpec Glow;

    /// <summary>
    /// A mesh gradient filling the node's rounded rect, painted as a <see cref="DrawOpKind.MeshGradient"/> op under its
    /// background material and fill and drifting on <see cref="Surface.Time"/>; null, the default, draws none. It holds
    /// its first frame under the Look's <c>ReduceMotion</c> and gives way to the Look's <c>Background</c> under
    /// <c>IncreaseContrast</c>.
    /// </summary>
    public MeshGradientSpec? Mesh;

    /// <summary>
    /// When set, the node's subtree tilts toward the pointer while the pointer is over the node (or anything inside it),
    /// lifting and catching the spec's sheen, and springs back on the Look's <c>Spring</c> when it leaves; painted between
    /// <see cref="DrawOpKind.BeginTilt"/> and <see cref="DrawOpKind.EndTilt"/> ops. Hit testing stays on the untilted
    /// rects. A tilt inside a tilted node is ignored, and nothing tilts under the Look's <c>ReduceMotion</c>.
    /// </summary>
    public TiltSpec? Tilt;

    /// <summary>
    /// The parallax depth of the node inside a tilted ancestor, added to its parent's: 0 moves with the tilted node, 1
    /// floats the node and its subtree <see cref="TiltSpec.Parallax"/> units above it, so it shifts against the turn.
    /// Ignored outside a tilt.
    /// </summary>
    public float Depth;

    /// <summary>
    /// A matched transition key (<see cref="Surface.MatchKey"/> makes one from a name); 0 is none. When a node with a
    /// key is first declared as another node with the same key stops being declared, is exiting, or is still declared
    /// but leaving (a <see cref="Components.NavigationStack"/> push or pop), the new node starts at the other's last
    /// rect, corner radius and opacity and springs to its own on the Look's <c>Spring</c>, flying over everything else,
    /// while the other's last paint moves with it and fades out over the new node's content fading in; the other's own
    /// exit transition is skipped and, while it stays declared, it is hidden until the flight lands. Without a partner
    /// the key does nothing. Under the Look's <c>ReduceMotion</c> the pair cross-fades in place.
    /// </summary>
    public ulong Match;

    /// <summary>The layout half: axis, alignment, spacing, padding and dimensions. Reads as <see cref="LayoutStyle.Default"/> until set; a style assigned here should start from that default too.</summary>
    public LayoutStyle Layout
    {
        readonly get => layoutSet ? layout : LayoutStyle.Default;
        set
        {
            layout = value;
            layoutSet = true;
        }
    }

    /// <summary>Takes keyboard focus in declaration order. Off unless set, except on a pressable, which takes focus unless this is set to false (a scrim sets it).</summary>
    public bool Focusable
    {
        readonly get => focusable;
        set
        {
            focusable = value;
            focusableSet = true;
        }
    }

    internal readonly bool FocusableSet => focusableSet;

    /// <summary>The opacity of the whole subtree, 1 by default; it multiplies into every op below the node.</summary>
    public float Opacity
    {
        readonly get => 1f - transparency;
        set => transparency = 1f - value;
    }

    /// <summary>The stacking axis of the children.</summary>
    public Axis Axis
    {
        readonly get => Layout.Axis;
        set
        {
            var current = Layout;
            current.Axis = value;
            Layout = current;
        }
    }

    /// <summary>Where the children sit on the cross axis.</summary>
    public Align Align
    {
        readonly get => Layout.Align;
        set
        {
            var current = Layout;
            current.Align = value;
            Layout = current;
        }
    }

    /// <summary>How the children spread along the main axis when nothing fills.</summary>
    public Justify Justify
    {
        readonly get => Layout.Justify;
        set
        {
            var current = Layout;
            current.Justify = value;
            Layout = current;
        }
    }

    /// <summary>The gap between children.</summary>
    public float Spacing
    {
        readonly get => Layout.Spacing;
        set
        {
            var current = Layout;
            current.Spacing = value;
            Layout = current;
        }
    }

    /// <summary>The space inside the edges.</summary>
    public Insets Padding
    {
        readonly get => Layout.Padding;
        set
        {
            var current = Layout;
            current.Padding = value;
            Layout = current;
        }
    }

    /// <summary>The width.</summary>
    public Dimension Width
    {
        readonly get => Layout.Width;
        set
        {
            var current = Layout;
            current.Width = value;
            Layout = current;
        }
    }

    /// <summary>The height.</summary>
    public Dimension Height
    {
        readonly get => Layout.Height;
        set
        {
            var current = Layout;
            current.Height = value;
            Layout = current;
        }
    }

    /// <summary>A translation after layout; siblings do not move.</summary>
    public Vector2 Offset
    {
        readonly get => Layout.Offset;
        set
        {
            var current = Layout;
            current.Offset = value;
            Layout = current;
        }
    }
}

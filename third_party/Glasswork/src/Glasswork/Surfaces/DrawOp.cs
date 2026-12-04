using System.Numerics;
using Glasswork.Effects;

namespace Glasswork.Surfaces;

/// <summary>One paint instruction in pixels relative to the surface origin, with the subtree's opacity already multiplied into its colour.</summary>
public struct DrawOp
{
    /// <summary>What to paint.</summary>
    public DrawOpKind Kind;

    /// <summary>The box the op paints into.</summary>
    public Rect Rect;

    /// <summary>The corner radii, in pixels.</summary>
    public Corners Radius;

    /// <summary>The corner curve.</summary>
    public CornerStyle CornerStyle;

    /// <summary>The fill, border, shadow, text, icon or tint colour; for a material, its alpha is the opacity.</summary>
    public Color Color;

    /// <summary>The border width, the shadow blur, the icon size or the arc stroke, in pixels.</summary>
    public float Thickness;

    /// <summary>The shadow displacement, in pixels.</summary>
    public Vector2 Offset;

    /// <summary>The material of a <see cref="DrawOpKind.Material"/> op.</summary>
    public MaterialSpec Material;

    /// <summary>Where the text of a <see cref="DrawOpKind.Text"/> or <see cref="DrawOpKind.Icon"/> op starts in <see cref="Surface.Chars"/>.</summary>
    public int TextStart;

    /// <summary>How many characters the op's text spans.</summary>
    public int TextLength;

    /// <summary>The text role and weight.</summary>
    public TextStyle Style;

    /// <summary>The horizontal alignment of the text inside the rect.</summary>
    public TextAlign Align;

    /// <summary>The line limit of the text; 0 is unlimited.</summary>
    public int MaxLines;

    /// <summary>How the text gives way when it does not fit.</summary>
    public TextTruncation Truncation;

    /// <summary>The texture of an <see cref="DrawOpKind.Image"/> op.</summary>
    public nint Texture;

    /// <summary>The texture coordinates of an image: the top-left pair then the bottom-right pair.</summary>
    public Vector4 Uv;

    /// <summary>Where an arc starts, in radians, 0 at the top and clockwise.</summary>
    public float StartAngle;

    /// <summary>Where an arc ends, in radians, 0 at the top and clockwise.</summary>
    public float EndAngle;

    /// <summary>The clip in force at an <see cref="DrawOpKind.EmbedSlot"/> op, in pixels relative to the surface origin; empty on every other op.</summary>
    public Rect Clip;

    /// <summary>
    /// <see cref="DrawOpKind.Text"/> and <see cref="DrawOpKind.Icon"/> ops: how large the op draws against the box it
    /// was laid out in, below 1 while a <see cref="TransitionKind.Scale"/> transition shrinks its subtree. <see cref="Rect"/>
    /// is the scaled box, so <c>Rect.Width / Scale</c> is the width the text was measured at: the painter wraps and
    /// truncates against that and draws the glyphs at <see cref="Scale"/> times their size. 0, the default, reads as 1.
    /// </summary>
    public float Scale;

    /// <summary>
    /// <see cref="DrawOpKind.Shimmer"/> ops: the area the highlight sweeps across, in pixels relative to the surface
    /// origin. It is the whole surface, so every skeleton in it shares one sweep; empty on every other op.
    /// </summary>
    public Rect SweepArea;

    /// <summary><see cref="DrawOpKind.Shimmer"/> ops: the surface's clock, in seconds, when the op was emitted, which places the sweep; 0 on every other op.</summary>
    public double SweepTime;

    /// <summary>
    /// <see cref="DrawOpKind.BeginFade"/> ops: how far the scroll container's content can still move past each edge of
    /// <see cref="Rect"/>, in pixels (top and bottom for a vertical scroll, left and right for a horizontal one); zero on
    /// every other op.
    /// </summary>
    public Insets FadeRoom;

    /// <summary>The glow of a <see cref="DrawOpKind.Glow"/> op; its colour is <see cref="Color"/>, which carries the subtree's opacity, and its radius is logical.</summary>
    public GlowSpec Glow;

    /// <summary>The field of a <see cref="DrawOpKind.MeshGradient"/> op.</summary>
    public MeshGradientSpec Mesh;

    /// <summary><see cref="Surface.Time"/> when a <see cref="DrawOpKind.Glow"/> or <see cref="DrawOpKind.MeshGradient"/> op was emitted, 0 under reduced motion so the effect holds still.</summary>
    public double Time;

    /// <summary>
    /// The parallax depth of the op inside a <see cref="DrawOpKind.BeginTilt"/> and <see cref="DrawOpKind.EndTilt"/>
    /// pair: 0 turns with the tilted node, 1 floats its parallax above it (the sum of <see cref="BoxStyle.Depth"/> down
    /// the op's node's ancestors inside the tilt). 0 outside a tilt.
    /// </summary>
    public float Depth;
}

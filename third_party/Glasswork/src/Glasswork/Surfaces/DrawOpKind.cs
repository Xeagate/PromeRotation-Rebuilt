namespace Glasswork.Surfaces;

/// <summary>What a <see cref="DrawOp"/> paints.</summary>
public enum DrawOpKind
{
    /// <summary>Intersect the clip with the rect until the matching <see cref="PopClip"/>.</summary>
    PushClip = 0,

    /// <summary>Restore the clip of the matching <see cref="PushClip"/>.</summary>
    PopClip = 1,

    /// <summary>A flat rounded fill.</summary>
    Fill = 2,

    /// <summary>A rounded stroke of <see cref="DrawOp.Thickness"/> inside the rect.</summary>
    Border = 3,

    /// <summary>A material: glass through the layer when present, else the Look's fill for the kind.</summary>
    Material = 4,

    /// <summary>A soft shadow blurred by <see cref="DrawOp.Thickness"/> and displaced by <see cref="DrawOp.Offset"/>.</summary>
    Shadow = 5,

    /// <summary>Text wrapped and truncated into the rect.</summary>
    Text = 6,

    /// <summary>A glyph of <see cref="DrawOp.Thickness"/> pixels centred in the rect.</summary>
    Icon = 7,

    /// <summary>A texture stretched over the rect with rounded corners.</summary>
    Image = 8,

    /// <summary>An arc of <see cref="DrawOp.Thickness"/> stroked inside the rect from <see cref="DrawOp.StartAngle"/> to <see cref="DrawOp.EndAngle"/>.</summary>
    Arc = 9,

    /// <summary>
    /// Paints nothing: marks where an <see cref="Surface.Embed"/> leaf sits in the paint order, so a host draws that
    /// widget after the ops before the marker and under the ops after it. The rect is the leaf's and
    /// <see cref="DrawOp.Clip"/> the clip in force there. The display list holds one per embed declared that frame, in
    /// declaration order.
    /// </summary>
    EmbedSlot = 10,

    /// <summary>A coloured glow around the rect, <see cref="DrawOp.Glow"/> in <see cref="DrawOp.Color"/> (the subtree's opacity in its alpha), pulsing on <see cref="DrawOp.Time"/>.</summary>
    Glow = 11,

    /// <summary>A mesh gradient filling the rounded rect, <see cref="DrawOp.Mesh"/> at <see cref="DrawOp.Time"/>, the alpha of <see cref="DrawOp.Color"/> its opacity.</summary>
    MeshGradient = 12,

    /// <summary>
    /// A skeleton placeholder: the rect filled with the Look's <c>SecondaryFill</c>, a soft highlight band sweeping
    /// across it on <see cref="Glasswork.Effects.ShimmerMath"/>'s period, placed by <see cref="DrawOp.SweepArea"/> and
    /// <see cref="DrawOp.SweepTime"/>. The alpha of <see cref="DrawOp.Color"/> is the opacity.
    /// </summary>
    Shimmer = 13,

    /// <summary>
    /// Paints nothing: what is painted from here to the matching <see cref="EndFade"/> fades out near the edges of the
    /// rect, a scroll container's visible box, by vertex alpha. <see cref="DrawOp.Thickness"/> is how far the fade
    /// reaches in from an edge, in pixels, and <see cref="DrawOp.FadeRoom"/> how far the content can still scroll past
    /// each edge; an edge fades only while there is room past it.
    /// </summary>
    BeginFade = 14,

    /// <summary>Paints nothing: closes the innermost open <see cref="BeginFade"/>.</summary>
    EndFade = 15,

    /// <summary>
    /// Opens a tilted node: every op until the matching <see cref="EndTilt"/> is drawn, then turned toward the pointer
    /// with its <see cref="DrawOp.Depth"/>. <see cref="DrawOp.Rect"/>, <see cref="DrawOp.Radius"/> and
    /// <see cref="DrawOp.CornerStyle"/> are the node's; <see cref="DrawOp.StartAngle"/> is the pitch and
    /// <see cref="DrawOp.EndAngle"/> the yaw, in degrees; <see cref="DrawOp.Scale"/> is the lift;
    /// <see cref="DrawOp.Thickness"/> the parallax in pixels; <see cref="DrawOp.Color"/> the sheen, white at the
    /// strength it shows at (transparent for none); <see cref="DrawOp.Offset"/> where the sheen sits from the rect's centre, in pixels.
    /// </summary>
    BeginTilt = 16,

    /// <summary>Closes the tilt the last <see cref="BeginTilt"/> opened and draws its sheen.</summary>
    EndTilt = 17,
}

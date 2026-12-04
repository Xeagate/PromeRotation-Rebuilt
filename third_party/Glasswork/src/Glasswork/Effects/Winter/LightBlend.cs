namespace Glasswork.Effects;

/// <summary>How a light (a bulb's glow, an aurora, a firework) blends with what is behind it.</summary>
public enum LightBlend : byte
{
    /// <summary>
    /// The light adds to what is behind it, so overlapping lights bloom toward white, through the glass layer's
    /// additive blend (a draw callback). Where the layer cannot record it, the light takes the <see cref="Alpha"/> path.
    /// </summary>
    Additive = 0,

    /// <summary>
    /// Plain alpha blending with colours tuned for it: brighter cores and lighter halos, so lights still glow rather than
    /// grey. The path for light Looks, where additive light vanishes into the background, and for renderers that skip
    /// draw callbacks.
    /// </summary>
    Alpha = 1,
}

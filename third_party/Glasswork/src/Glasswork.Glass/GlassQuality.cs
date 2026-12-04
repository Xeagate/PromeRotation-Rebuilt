namespace Glasswork.Glass;

/// <summary>The quality ladder the glass steps down when it must stay inside its budget or cannot capture the backdrop.</summary>
public enum GlassQuality
{
    /// <summary>Refraction, dispersion, frost, light and shadow.</summary>
    Full = 0,

    /// <summary>The same with one backdrop read per pixel: no colour split at the rim.</summary>
    NoDispersion = 1,

    /// <summary>Frost, tint, the hairline and the shadow only: no refraction, no specular lobes.</summary>
    BlurOnly = 2,

    /// <summary>
    /// The cheapest rung that still captures: <see cref="BlurOnly"/> with at most two blur levels and one backdrop read
    /// per pixel, the half resolution blur for frosted glass and the sharp copy for clear glass, so the padded region,
    /// the blur chain and the composite all shrink. The tint, the legibility dim, the hairline and the shadow stay.
    /// </summary>
    Reduced = 3,

    /// <summary>No capture at all: a translucent fill in the material's appearance and tint, with a rim.</summary>
    Flat = 4,
}

namespace Glasswork;

/// <summary>
/// A Look's own adjustments to every glass material it draws, applied on top of the preset the material starts from.
/// Each knob is signed and zero leaves its fields exactly as the preset has them, so <c>default(GlassStyle)</c> changes
/// nothing. A scaling knob multiplies its fields by one plus its value, never by less than zero: -1 turns them off,
/// 0.5 makes them one and a half times as strong, 1 doubles them. An adding knob adds its value to its field.
/// </summary>
public readonly record struct GlassStyle
{
    /// <summary>
    /// Scales the hairline just inside the edge (the material's <c>EdgeLineStrength</c>) by one plus the value, never
    /// below zero: -1 removes the hairline, 1 doubles it.
    /// </summary>
    public float EdgeLight { get; init; }

    /// <summary>
    /// Scales the light the rim catches, its strength (<c>Specular</c>) and the width of its band (<c>RimWidth</c>),
    /// both by one plus the value, never below zero: -1 removes the highlight, 1 doubles it and widens its band twice.
    /// </summary>
    public float Highlight { get; init; }

    /// <summary>
    /// Scales the refracting rim, its width (<c>Bezel</c>) and how far it bends the backdrop (<c>Depth</c>), both by one
    /// plus the value, never below zero: -1 makes a flat sheet that bends nothing, 1 a rim twice as wide and deep.
    /// </summary>
    public float Refraction { get; init; }

    /// <summary>
    /// Scales the colour split of the refracted backdrop (<c>Dispersion</c>) by one plus the value, never below zero:
    /// -1 removes the colour fringe, 1 doubles it.
    /// </summary>
    public float Dispersion { get; init; }

    /// <summary>
    /// Adds to how blurred the backdrop shows through the body (<c>Frost</c>), the sum clamped to [0, 1]: a negative
    /// value clears the glass toward the sharp backdrop, a positive one frosts it.
    /// </summary>
    public float Frost { get; init; }

    /// <summary>
    /// Adds to the film over the body (<c>Lift</c>): a positive value lifts it toward white, a negative one dims it
    /// over bright backdrops.
    /// </summary>
    public float Lift { get; init; }

    /// <summary>
    /// Scales the colour of the backdrop around its luma (<c>Saturation</c>) by one plus the value, never below zero:
    /// -1 shows the backdrop in grey, 1 doubles the saturation.
    /// </summary>
    public float Saturation { get; init; }

    /// <summary>
    /// Scales the drop shadow under the glass (<c>ShadowOpacity</c>) by one plus the value, never below zero: -1
    /// removes it, 1 makes it twice as dark.
    /// </summary>
    public float Shadow { get; init; }

    /// <summary>
    /// Adds to how much of the material's tint colour shows (<c>TintAmount</c>), the sum clamped to [0, 1]. A material
    /// with no tint colour of its own tints toward black, so a positive value smokes clear dark glass.
    /// </summary>
    public float Tint { get; init; }
}

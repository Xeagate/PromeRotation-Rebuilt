using System;

namespace Glasswork;

/// <summary>A description of a surface's material, free of any renderer. The backend maps it to glass or to a fill.</summary>
/// <param name="Kind">What the surface is made of.</param>
/// <param name="Tint">A colour wash over the material.</param>
/// <param name="TintAmount">How much of the wash shows, 0 to 1.</param>
/// <param name="Intensity">Scales the glass depth and dispersion; 1 is the preset.</param>
/// <param name="Amount">The clear-to-tinted glass amount for this surface alone, or null for the Look's.</param>
/// <param name="Appearance">Light or dark tuning, or the Look's.</param>
/// <param name="Layered">Glass that takes its own capture so it refracts glass drawn before it (a lens over a control).</param>
/// <param name="Lens">The lens strength of a glass material: 0 leaves the body flat, 1 pulls what is under it strongly toward its centre.</param>
public readonly record struct MaterialSpec(
    MaterialKind Kind,
    Color Tint = default,
    float TintAmount = 0f,
    float Intensity = 1f,
    float? Amount = null,
    MaterialAppearance Appearance = MaterialAppearance.Auto,
    bool Layered = false,
    float Lens = 0f)
{
    private const float DefaultLensStrength = 0.6f;

    /// <summary>
    /// A wash over the material that runs from clear at its top edge to this colour at its bottom edge, so a pane deepens
    /// or brightens toward its foot as the game's Clear windows do. Transparent, the default, draws none; increased
    /// contrast drops it.
    /// </summary>
    public Color Shade { get; init; }

    /// <summary>
    /// A hairline of this colour along the inside of the material's top edge, between its top corners: the light caught
    /// on a pane's rim. Transparent, the default, draws none; increased contrast drops it.
    /// </summary>
    public Color Sheen { get; init; }

    /// <summary>No material.</summary>
    public static readonly MaterialSpec None = new(MaterialKind.None);

    /// <summary>The Look's solid fill.</summary>
    public static readonly MaterialSpec Solid = new(MaterialKind.Solid);

    /// <summary>Heavily diffused glass.</summary>
    public static readonly MaterialSpec Frosted = new(MaterialKind.Frosted);

    /// <summary>The everyday glass.</summary>
    public static readonly MaterialSpec Glass = new(MaterialKind.Glass);

    /// <summary>A clear lens; takes its own capture.</summary>
    public static readonly MaterialSpec ClearGlass = new(MaterialKind.ClearGlass, Layered: true);

    /// <summary>True for a kind the glass layer renders.</summary>
    public bool IsGlass => Kind is MaterialKind.Frosted or MaterialKind.Glass or MaterialKind.ClearGlass;

    /// <summary>The everyday glass washed with a colour.</summary>
    public static MaterialSpec Tinted(Color color, float amount = 0.35f) =>
        new(MaterialKind.Glass, color, Math.Clamp(amount, 0f, 1f));

    /// <summary>A clear lens over a control (a switch knob, a slider thumb): clear glass with its own capture that pulls what is under it toward its centre by <paramref name="lens"/>.</summary>
    public static MaterialSpec ClearLens(float lens = DefaultLensStrength) =>
        new(MaterialKind.ClearGlass, Layered: true, Lens: Math.Clamp(lens, 0f, 1f));

    /// <summary>The same material at its own glass amount.</summary>
    public MaterialSpec WithAmount(float amount) => this with { Amount = Math.Clamp(amount, 0f, 1f) };

    /// <summary>The same material in a fixed appearance.</summary>
    public MaterialSpec WithAppearance(MaterialAppearance appearance) => this with { Appearance = appearance };
}

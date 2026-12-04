using System;
using System.Numerics;

namespace Glasswork.Glass;

/// <summary>
/// Every knob of the glass, authored at 1x UI scale in pixels. See docs/glass.md for what each one does. Start from a
/// preset, adjust with <c>with</c>, then <see cref="Scaled"/> by the host's UI scale before drawing.
/// </summary>
public struct GlassMaterial
{
    /// <summary>The most shapes one draw can merge.</summary>
    public const int MaxShapes = 4;

    private const float ClearFrost = 0.05f;
    private const float DarkSmokeAmount = 0.6f;
    private static readonly Color DarkSmoke = new(0.09f, 0.09f, 0.11f);

    /// <summary>Width of the refracting rim.</summary>
    public float Bezel;

    /// <summary>Refraction thickness: how far the rim bends the backdrop.</summary>
    public float Depth;

    /// <summary>The rim's height profile: 0 a squircle, 1 a circle.</summary>
    public float RimProfile;

    /// <summary>Snell's refractive index.</summary>
    public float RefractiveIndex;

    /// <summary>Per-channel spread of the refracted offset.</summary>
    public float Dispersion;

    /// <summary>0 shows the sharp backdrop, 1 the blurred one.</summary>
    public float Frost;

    /// <summary>Dual Kawase levels, 1 to 4.</summary>
    public int BlurLevels;

    /// <summary>Kawase tap offset in texels.</summary>
    public float BlurSpread;

    /// <summary>Colour saturation around luma; 1 leaves it.</summary>
    public float Saturation;

    /// <summary>A positive film lifts toward white; a negative one dims over bright backdrops.</summary>
    public float Lift;

    /// <summary>The colour wash.</summary>
    public Color Tint;

    /// <summary>How much of the wash shows, 0 to 1.</summary>
    public float TintAmount;

    /// <summary>
    /// How far the body dims toward black where the frosted backdrop behind it is too bright for white ink to keep a
    /// 4.5:1 contrast: 0 never dims, 1 dims exactly as far as that contrast needs. A dark backdrop is never touched.
    /// </summary>
    public float AdaptiveTint;

    /// <summary>Strength of the highlight.</summary>
    public float Specular;

    /// <summary>Width of the highlight band at the edge.</summary>
    public float RimWidth;

    /// <summary>Unit direction toward the light.</summary>
    public Vector2 LightDirection;

    /// <summary>Darkening on the unlit side of the bezel.</summary>
    public float InnerShadow;

    /// <summary>Opacity of the drop shadow.</summary>
    public float ShadowOpacity;

    /// <summary>Falloff distance of the drop shadow.</summary>
    public float ShadowRadius;

    /// <summary>Offset of the drop shadow.</summary>
    public Vector2 ShadowOffset;

    /// <summary>Superellipse exponent of the corners: 2 circular, 4.2 continuous.</summary>
    public float CornerExponent;

    /// <summary>Smooth-min radius for merging shapes; 0 keeps them apart.</summary>
    public float MergeSmoothness;

    /// <summary>Whole-material fade.</summary>
    public float Opacity;

    /// <summary>Where the touch glow sits, in target pixels.</summary>
    public Vector2 GlowPoint;

    /// <summary>Strength of the touch glow.</summary>
    public float GlowAmount;

    /// <summary>Radius of the touch glow.</summary>
    public float GlowRadius;

    /// <summary>Strength of the hairline just inside the edge.</summary>
    public float EdgeLineStrength;

    /// <summary>Width of the hairline.</summary>
    public float EdgeLineWidth;

    /// <summary>How much the frost thins toward the rim, so a frosted sheet keeps a sharp refractive edge.</summary>
    public float RimFrostRelief;

    /// <summary>Strength of a lens over the whole body that pulls the backdrop toward the shape's centre: 0 leaves the body flat, 1 is a strong magnifier.</summary>
    public float Lens;

    /// <summary>Amplitude in pixels of a slow flowing warp over the refracted backdrop, advanced by the renderer's flow time; 0 keeps the glass still.</summary>
    public float FlowWarp;

    /// <summary>
    /// Luminance grain added in the composite, 0 to 1: signed noise centred on zero, so it adds no brightness on
    /// average, and fixed to the screen's pixels, so it never flickers. 0, every preset's value, leaves the glass clean;
    /// 0.04 is a typical film grain, enough to hide the bands eight bit colour leaves in a smooth frost.
    /// </summary>
    public float Grain;

    /// <summary>
    /// Ice on the glass, 0 to 1: the rime texture's crystals frost the glass where they lie, whiten it a little and bend
    /// the backdrop along their slope (<see cref="RimeRefraction"/>), tied to the shape so they move with it. 0, every
    /// preset's value, leaves the glass as it was; the term sits behind a branch on it. The crystals come from
    /// <see cref="RimeTexture"/>, or the layer's generated rime when that is 0; where glass cannot draw, the fallback
    /// fill takes the texture as a sprite instead.
    /// </summary>
    public float Rime;

    /// <summary>Pixels per texel of the rime texture, so 2 shows its crystals twice as large; 0 takes 1. <see cref="Scaled"/> multiplies it by the UI scale while <see cref="Rime"/> is on.</summary>
    public float RimeScale;

    /// <summary>How far, in pixels, the ice bends the backdrop where its texture is steepest; 0 leaves the backdrop where it is. <see cref="Scaled"/> multiplies it by the UI scale.</summary>
    public float RimeRefraction;

    /// <summary>
    /// The ice for this material: an ImGui texture id (a Direct3D 11 shader resource view) whose alpha is the ice,
    /// tiled across the shape from its corner. 0 takes the layer's generated rime (<c>GlassLayer.RimeTexture</c>). The
    /// texture is the caller's: it must outlive the frames that draw with it.
    /// </summary>
    public nint RimeTexture;

    /// <summary>
    /// A wipe mask for the ice: an ImGui texture id stretched over the shapes' bounds whose alpha keeps the ice where it
    /// is 1 and clears it where it is 0, so a pane can be wiped and regrow (<c>FrostMask</c> uploads a frost field into
    /// one). 0 keeps the ice everywhere.
    /// </summary>
    public nint RimeWipe;

    /// <summary>Light tuning: a milky lift and a quieter highlight, for dark ink.</summary>
    public bool LightAppearance;

    /// <summary>Takes its own capture when drawn, so it refracts glass drawn before it in the same group.</summary>
    public bool Layered;

    /// <summary>The everyday frosted glass.</summary>
    public static GlassMaterial Regular => new()
    {
        Bezel = 28f,
        Depth = 40f,
        RimProfile = 1f,
        RefractiveIndex = 1.5f,
        Dispersion = 0.06f,
        Frost = 0.9f,
        BlurLevels = 3,
        BlurSpread = 2.4f,
        Saturation = 1.55f,
        Lift = 0.1f,
        Tint = Color.Transparent,
        TintAmount = 0f,
        AdaptiveTint = 1f,
        Specular = 0.9f,
        RimWidth = 1.6f,
        LightDirection = Vector2.Normalize(new Vector2(-0.6f, -0.8f)),
        InnerShadow = 0.06f,
        ShadowOpacity = 0.07f,
        ShadowRadius = 14f,
        ShadowOffset = new Vector2(0f, 2f),
        CornerExponent = CornerCurve.ContinuousExponent,
        MergeSmoothness = 0f,
        Opacity = 1f,
        EdgeLineStrength = 0.5f,
        EdgeLineWidth = 1.1f,
        RimFrostRelief = 0.25f,
    };

    /// <summary>Nearly transparent glass: a lens over content, dimmed only where the backdrop is bright.</summary>
    public static GlassMaterial Clear => Regular with
    {
        Dispersion = 0.08f,
        Frost = 0.06f,
        BlurLevels = 1,
        Saturation = 1.4f,
        Lift = -0.2f,
        AdaptiveTint = 0f,
        Specular = 1.1f,
        EdgeLineStrength = 0.55f,
        RimFrostRelief = 0f,
        Layered = true,
    };

    /// <summary>A thin sheet with a narrow rim, for small controls.</summary>
    public static GlassMaterial Thin => Regular with
    {
        Bezel = 18f,
        Depth = 24f,
        Frost = 0.7f,
        BlurLevels = 2,
    };

    /// <summary>A thick slab with a wide rim, for panels.</summary>
    public static GlassMaterial Thick => Regular with
    {
        Bezel = 36f,
        Depth = 56f,
        Frost = 1f,
        BlurLevels = 4,
    };

    /// <summary>The everyday glass tuned for dark ink.</summary>
    public static GlassMaterial RegularLight => Regular with
    {
        LightAppearance = true,
        Saturation = 1.3f,
        Lift = 0.48f,
        AdaptiveTint = 0f,
        Specular = 0.55f,
        InnerShadow = 0.05f,
        ShadowOpacity = 0.1f,
        EdgeLineStrength = 0.75f,
    };

    /// <summary>The clear lens tuned for dark ink.</summary>
    public static GlassMaterial ClearLight => Clear with
    {
        LightAppearance = true,
        Saturation = 1.25f,
        Lift = 0.16f,
        Specular = 0.7f,
        ShadowOpacity = 0.09f,
        EdgeLineStrength = 0.75f,
    };

    /// <summary>The regular or clear glass for an appearance.</summary>
    public static GlassMaterial ForAppearance(bool light, bool clear = false) =>
        light ? (clear ? ClearLight : RegularLight) : (clear ? Clear : Regular);

    /// <summary>Regular glass washed with a colour.</summary>
    public static GlassMaterial Tinted(Color color, float amount, bool light = false) =>
        (light ? RegularLight : Regular) with
        {
            Tint = color with { A = 1f },
            TintAmount = Math.Clamp(amount, 0f, 1f),
            Lift = light ? 0.1f : 0.02f,
        };

    /// <summary>
    /// The clear-to-tinted slider: 0 is ultra clear, 0.5 returns this material unchanged, 1 is fully frosted and tinted.
    /// A light material lifts toward milk, a dark one smokes toward a neutral dark, so ink made for the appearance keeps
    /// its contrast. The rim keeps refracting at both ends.
    /// </summary>
    public readonly GlassMaterial WithAmount(float amount)
    {
        amount = Math.Clamp(amount, 0f, 1f);
        if (MathF.Abs(amount - 0.5f) < 1e-4f)
        {
            return this;
        }

        var result = this;
        if (amount < 0.5f)
        {
            var toward = (0.5f - amount) * 2f;
            result.Frost = Lerp(Frost, ClearFrost, toward);
            result.BlurLevels = Math.Max(1, (int)MathF.Round(Lerp(BlurLevels, 1f, toward)));
            result.Lift = MathF.Max(Lift - 0.3f * toward, -0.45f);
            result.Saturation = Lerp(Saturation, MathF.Max(Saturation, 1.4f), toward);
            result.Specular = Specular * Lerp(1f, 1.15f, toward);
            result.RimFrostRelief = RimFrostRelief * (1f - toward);
            result.TintAmount = TintAmount * (1f - toward);
            result.AdaptiveTint = AdaptiveTint * (1f - toward);
            return result;
        }

        var tinted = (amount - 0.5f) * 2f;
        result.Frost = Lerp(Frost, 1f, tinted);
        result.BlurLevels = Math.Clamp((int)MathF.Round(Lerp(BlurLevels, 4f, tinted)), 1, 4);
        if (LightAppearance)
        {
            result.Lift = MathF.Max(Lift, MathF.Min(Lift + 0.4f * tinted, 0.72f));
        }
        else
        {
            result.Tint = TintAmount > 0f ? Tint : DarkSmoke;
            result.TintAmount = Lerp(TintAmount, MathF.Max(TintAmount, DarkSmokeAmount), tinted);
            result.Lift = Lift * (1f - tinted);
        }

        result.Saturation = Lerp(Saturation, 1.1f, tinted);
        result.Depth = Depth * Lerp(1f, 0.85f, tinted);
        result.Dispersion = Dispersion * (1f - 0.5f * tinted);
        result.EdgeLineStrength = MathF.Min(1f, EdgeLineStrength + 0.25f * tinted);
        result.RimFrostRelief = Lerp(RimFrostRelief, MathF.Max(RimFrostRelief, 0.6f), tinted);
        return result;
    }

    /// <summary>
    /// The material with a Look's glass style applied: each scaling knob multiplies its fields by one plus its value
    /// (never below zero) and each adding knob adds to its field, Frost and TintAmount clamped to [0, 1]. A knob at zero
    /// leaves its fields untouched, so <c>default(GlassStyle)</c> returns this material unchanged. Apply it before
    /// <see cref="Scaled"/>; it scales lengths by factors, not by the UI scale.
    /// </summary>
    public readonly GlassMaterial WithStyle(in GlassStyle style)
    {
        var result = this;
        result.EdgeLineStrength = ScaledBy(EdgeLineStrength, style.EdgeLight);
        result.Specular = ScaledBy(Specular, style.Highlight);
        result.RimWidth = ScaledBy(RimWidth, style.Highlight);
        result.Bezel = ScaledBy(Bezel, style.Refraction);
        result.Depth = ScaledBy(Depth, style.Refraction);
        result.Dispersion = ScaledBy(Dispersion, style.Dispersion);
        result.Frost = AddedClamped(Frost, style.Frost);
        result.Lift = Lift + style.Lift;
        result.Saturation = ScaledBy(Saturation, style.Saturation);
        result.ShadowOpacity = ScaledBy(ShadowOpacity, style.Shadow);
        result.TintAmount = AddedClamped(TintAmount, style.Tint);
        return result;
    }

    /// <summary>The material at a rung of the quality ladder. <see cref="GlassQuality.Flat"/> is the caller's to draw without a capture.</summary>
    public readonly GlassMaterial AtQuality(GlassQuality quality)
    {
        if (quality == GlassQuality.Full)
        {
            return this;
        }

        var result = this;
        result.Dispersion = 0f;
        if (quality == GlassQuality.NoDispersion)
        {
            return result;
        }

        result.Depth = 0f;
        result.Specular = 0f;
        result.InnerShadow = 0f;
        result.GlowAmount = 0f;
        result.Lens = 0f;
        result.FlowWarp = 0f;
        if (quality != GlassQuality.Reduced)
        {
            return result;
        }

        result.BlurLevels = Math.Clamp(BlurLevels, 1, 2);
        result.Frost = Frost >= 0.5f ? 1f : 0f;
        result.RimFrostRelief = 0f;
        return result;
    }

    /// <summary>Every length multiplied by the host's UI scale. Call once per draw; the blur spread grows by the square root so the look holds.</summary>
    public readonly GlassMaterial Scaled(float scale) => this with
    {
        Bezel = Bezel * scale,
        Depth = Depth * scale,
        RimWidth = RimWidth * scale,
        ShadowRadius = ShadowRadius * scale,
        ShadowOffset = ShadowOffset * scale,
        MergeSmoothness = MergeSmoothness * scale,
        GlowRadius = GlowRadius * scale,
        EdgeLineWidth = EdgeLineWidth * scale,
        FlowWarp = FlowWarp * scale,
        RimeScale = Rime > 0f ? (RimeScale > 0f ? RimeScale : 1f) * scale : RimeScale,
        RimeRefraction = RimeRefraction * scale,
        BlurSpread = BlurSpread * MathF.Max(1f, MathF.Sqrt(scale)),
    };

    private static float Lerp(float from, float to, float amount) => from + (to - from) * amount;

    private static float ScaledBy(float value, float adjustment) => value * MathF.Max(0f, 1f + adjustment);

    private static float AddedClamped(float value, float adjustment) => adjustment == 0f ? value : Math.Clamp(value + adjustment, 0f, 1f);
}

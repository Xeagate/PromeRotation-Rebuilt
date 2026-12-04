using System;

namespace Glasswork.Effects;

/// <summary>
/// The winter effects' specs with their colours taken from a Look: white snow, frost and lights that bloom on a dark
/// Look, deeper tints that still read on a light one. Each call builds its colour arrays, so build a preset once (and
/// again when the Look changes) and keep it rather than calling these every frame. Tune one with <c>with</c>:
/// <c>WinterPresets.Snow(look) with { Amount = 1f }</c>.
/// </summary>
public static class WinterPresets
{
    private const float DefaultSnowAmount = 0.6f;
    private const float LightSnowTint = 0.25f;
    private const float LightSnowAlpha = 0.55f;
    private const float DarkBokehAlpha = 0.55f;
    private const float LightBokehAlpha = 0.14f;
    private const float LightFrostTint = 0.4f;
    private const float LightFrostAlpha = 0.55f;
    private const float DarkAurora = 0.7f;
    private const float LightAurora = 0.45f;

    /// <summary>A gentle fall at amount 0.6: white flakes and cool white bokeh on a dark Look, the Look's <c>Label</c> tinted toward <c>Info</c> on a light one, where white would vanish.</summary>
    public static SnowSpec Snow(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return new SnowSpec
        {
            Amount = DefaultSnowAmount,
            Color = look.IsLight ? Color.Lerp(look.Label, look.Info, LightSnowTint).WithAlpha(LightSnowAlpha) : Color.White,
            BokehColor = look.IsLight ? look.Label.WithAlpha(LightBokehAlpha) : new Color(0.92f, 0.95f, 1f, DarkBokehAlpha),
        };
    }

    /// <summary>Frost reaching three fifths of the way in: a cool white on a dark Look, the Look's <c>Label</c> tinted toward <c>Info</c> on a light one.</summary>
    public static FrostSpec Frost(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return new FrostSpec
        {
            Color = look.IsLight ? Color.Lerp(look.Label, look.Info, LightFrostTint).WithAlpha(LightFrostAlpha) : new Color(0.93f, 0.97f, 1f),
        };
    }

    /// <summary>A twelve-bulb strand in <paramref name="mode"/>: red, amber, green, blue and warm white on a dark wire, deeper tints on a light Look.</summary>
    public static LightStringSpec Lights(Look look, LightMode mode = LightMode.Twinkle)
    {
        ArgumentNullException.ThrowIfNull(look);
        Color[] colors = look.IsLight
            ? [Color.FromHex(0xD8392E), Color.FromHex(0xE09A2C), Color.FromHex(0x2F9E52), Color.FromHex(0x2F6FD8), Color.FromHex(0xC8902E)]
            : [Color.FromHex(0xFF6054), Color.FromHex(0xFFCE6E), Color.FromHex(0x78DC8C), Color.FromHex(0x78AAFF), Color.FromHex(0xFFECC8)];
        return new LightStringSpec
        {
            Mode = mode,
            Wire = look.IsLight ? look.Label.WithAlpha(0.6f) : new Color(0.08f, 0.12f, 0.09f, 0.85f),
            Colors = colors,
        };
    }

    /// <summary>Two curtains rising from a green edge through teal into violet, at 0.7 on a dark Look and deeper and fainter on a light one.</summary>
    public static AuroraSpec Aurora(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        Color[] colors = look.IsLight
            ? [Color.FromHex(0x1FAF86), Color.FromHex(0x2A8FB8), Color.FromHex(0x6A4CE0)]
            : [Color.FromHex(0x4DF2C0), Color.FromHex(0x3FB8E0), Color.FromHex(0x7A5CFF)];
        return new AuroraSpec
        {
            Intensity = look.IsLight ? LightAurora : DarkAurora,
            Colors = colors,
        };
    }

    /// <summary>Colour pairs for <see cref="Fireworks.ShowColors"/>: gold, rose, ice and green, deeper on a light Look.</summary>
    public static Color[] FireworkColors(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return look.IsLight
            ?
            [
                Color.FromHex(0xD99A1E), Color.FromHex(0xC25A1A), Color.FromHex(0xD43C6A), Color.FromHex(0xA8285A),
                Color.FromHex(0x2F6FD8), Color.FromHex(0x1F4FA8), Color.FromHex(0x2F9E52), Color.FromHex(0x1F7A3C),
            ]
            :
            [
                Color.FromHex(0xFFCE6E), Color.FromHex(0xFF8A3D), Color.FromHex(0xFF6E96), Color.FromHex(0xFFC8DC),
                Color.FromHex(0x78BEFF), Color.FromHex(0xDCF0FF), Color.FromHex(0x7CE0A0), Color.FromHex(0xE6FFF0),
            ];
    }
}

using System;
using System.Numerics;

namespace Glasswork;

/// <summary>A colour with straight (not premultiplied) alpha, each channel 0 to 1 in the sRGB gamma space ImGui draws in.</summary>
/// <param name="R">Red.</param>
/// <param name="G">Green.</param>
/// <param name="B">Blue.</param>
/// <param name="A">Opacity.</param>
public readonly record struct Color(float R, float G, float B, float A = 1f)
{
    private const float ByteScale = 1f / 255f;
    private const int RedShift = 0;
    private const int GreenShift = 8;
    private const int BlueShift = 16;
    private const int AlphaShift = 24;

    /// <summary>Opaque white.</summary>
    public static readonly Color White = new(1f, 1f, 1f);

    /// <summary>Opaque black.</summary>
    public static readonly Color Black = new(0f, 0f, 0f);

    /// <summary>Fully transparent black.</summary>
    public static readonly Color Transparent = new(0f, 0f, 0f, 0f);

    /// <summary>True when the colour would change what it is drawn over.</summary>
    public bool IsVisible => A > 0f;

    /// <summary>A colour from a 0xRRGGBB value and an opacity.</summary>
    public static Color FromHex(uint rgb, float alpha = 1f) =>
        new(((rgb >> 16) & 0xFF) * ByteScale, ((rgb >> 8) & 0xFF) * ByteScale, (rgb & 0xFF) * ByteScale, alpha);

    /// <summary>A colour from byte channels.</summary>
    public static Color FromBytes(byte red, byte green, byte blue, byte alpha = 255) =>
        new(red * ByteScale, green * ByteScale, blue * ByteScale, alpha * ByteScale);

    /// <summary>A colour from ImGui's packed layout: red in the low byte, alpha in the high byte.</summary>
    public static Color FromAbgr(uint packed) =>
        new(((packed >> RedShift) & 0xFF) * ByteScale, ((packed >> GreenShift) & 0xFF) * ByteScale,
            ((packed >> BlueShift) & 0xFF) * ByteScale, ((packed >> AlphaShift) & 0xFF) * ByteScale);

    /// <summary>A colour from a vector in the same channel order.</summary>
    public static Color FromVector4(Vector4 value) => new(value.X, value.Y, value.Z, value.W);

    /// <summary>The colour packed the way ImGui's draw lists want it: red in the low byte, alpha in the high byte.</summary>
    public uint ToAbgr() =>
        ((uint)ToByte(R) << RedShift) | ((uint)ToByte(G) << GreenShift) | ((uint)ToByte(B) << BlueShift) |
        ((uint)ToByte(A) << AlphaShift);

    /// <summary>The colour as a vector in the same channel order.</summary>
    public Vector4 ToVector4() => new(R, G, B, A);

    /// <summary>The same colour at another opacity.</summary>
    public Color WithAlpha(float alpha) => this with { A = alpha };

    /// <summary>The same colour with its opacity multiplied.</summary>
    public Color MultiplyAlpha(float factor) => this with { A = A * factor };

    /// <summary>A straight blend of two colours, channel by channel.</summary>
    public static Color Lerp(Color from, Color to, float amount) => FromVector4(Vector4.Lerp(from.ToVector4(), to.ToVector4(), amount));

    /// <summary>Perceived brightness of the gamma-space channels, 0 to 1. Cheap, for picking ink over a backdrop.</summary>
    public float Luminance => 0.2126f * R + 0.7152f * G + 0.0722f * B;

    /// <summary>Relative luminance after linearising the channels, as contrast ratios are defined on.</summary>
    public float RelativeLuminance => 0.2126f * Linear(R) + 0.7152f * Linear(G) + 0.0722f * Linear(B);

    /// <summary>The contrast ratio between two colours, 1 to 21.</summary>
    public static float ContrastRatio(Color first, Color second)
    {
        var one = first.RelativeLuminance;
        var other = second.RelativeLuminance;
        return one > other ? (one + 0.05f) / (other + 0.05f) : (other + 0.05f) / (one + 0.05f);
    }

    /// <summary>The colour moved toward white by a fraction, keeping its opacity.</summary>
    public Color Lighten(float amount) => Lerp(this, White with { A = A }, amount);

    /// <summary>The colour moved toward black by a fraction, keeping its opacity.</summary>
    public Color Darken(float amount) => Lerp(this, Black with { A = A }, amount);

    private static byte ToByte(float channel) => (byte)Math.Clamp((int)MathF.Round(channel * 255f), 0, 255);

    private static float Linear(float channel) =>
        channel <= 0.04045f ? channel / 12.92f : MathF.Pow((channel + 0.055f) / 1.055f, 2.4f);
}

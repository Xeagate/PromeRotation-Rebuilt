using System;
using System.Numerics;

namespace Glasswork;

/// <summary>
/// A colour in Oklab, Björn Ottosson's perceptual space (2020): <see cref="L"/> is lightness from 0 (black) to 1
/// (white), <see cref="A"/> runs green to red and <see cref="B"/> blue to yellow, so the Euclidean distance between
/// two colours tracks how different they look and the chroma (the length of A and B) how vivid one is. The one
/// conversion the library uses: <see cref="Look.WithAccent"/> nudges accents in it and the accent palette bins images in it.
/// </summary>
internal readonly record struct Oklab(float L, float A, float B)
{
    /// <summary>How vivid the colour is: the distance from the grey axis.</summary>
    public float Chroma => MathF.Sqrt(A * A + B * B);

    /// <summary>The hue angle in radians, -pi to pi, with red near 0.5 and blue near -1.7.</summary>
    public float Hue => MathF.Atan2(B, A);

    /// <summary>The Oklab colour of a linear-light sRGB colour.</summary>
    public static Oklab FromLinear(float red, float green, float blue)
    {
        // Ottosson's published definition: linear sRGB to cone responses, then the cube roots to lightness and the two opponent axes.
        var longCone = MathF.Cbrt(0.4122214708f * red + 0.5363325363f * green + 0.0514459929f * blue);
        var mediumCone = MathF.Cbrt(0.2119034982f * red + 0.6806995451f * green + 0.1073969566f * blue);
        var shortCone = MathF.Cbrt(0.0883024619f * red + 0.2817188376f * green + 0.6299787005f * blue);
        return new Oklab(
            0.2104542553f * longCone + 0.7936177850f * mediumCone - 0.0040720468f * shortCone,
            1.9779984951f * longCone - 2.4285922050f * mediumCone + 0.4505937099f * shortCone,
            0.0259040371f * longCone + 0.7827717662f * mediumCone - 0.8086757660f * shortCone);
    }

    /// <summary>The Oklab colour of an sRGB colour, its opacity ignored.</summary>
    public static Oklab FromColor(Color color) => FromLinear(Decode(color.R), Decode(color.G), Decode(color.B));

    /// <summary>The distance between two colours: about 0.02 is the least difference an eye notices side by side.</summary>
    public static float Distance(in Oklab first, in Oklab second)
    {
        var lightness = first.L - second.L;
        var green = first.A - second.A;
        var blue = first.B - second.B;
        return MathF.Sqrt(lightness * lightness + green * green + blue * blue);
    }

    /// <summary>The colour in linear-light sRGB, unclamped: a channel below 0 or above 1 means the colour is outside the sRGB gamut.</summary>
    public Vector3 ToLinear()
    {
        // The inverse of the matrices in FromLinear.
        var longCone = L + 0.3963377774f * A + 0.2158037573f * B;
        var mediumCone = L - 0.1055613458f * A - 0.0638541728f * B;
        var shortCone = L - 0.0894841775f * A - 1.2914855480f * B;
        longCone *= longCone * longCone;
        mediumCone *= mediumCone * mediumCone;
        shortCone *= shortCone * shortCone;
        return new Vector3(
            4.0767416621f * longCone - 3.3077115913f * mediumCone + 0.2309699292f * shortCone,
            -1.2684380046f * longCone + 2.6097574011f * mediumCone - 0.3413193965f * shortCone,
            -0.0041960863f * longCone - 0.7034186147f * mediumCone + 1.7076147010f * shortCone);
    }

    /// <summary>The sRGB colour, opaque, each channel clamped into the gamut.</summary>
    public Color ToColor()
    {
        var linear = ToLinear();
        return new Color(Encode(linear.X), Encode(linear.Y), Encode(linear.Z));
    }

    /// <summary>An sRGB channel in linear light, by the sRGB transfer function (IEC 61966-2-1).</summary>
    public static float Decode(float channel) =>
        channel <= 0.04045f ? channel / 12.92f : MathF.Pow((channel + 0.055f) / 1.055f, 2.4f);

    /// <summary>A linear-light channel clamped to 0 to 1 and encoded by the sRGB transfer function.</summary>
    public static float Encode(float linear)
    {
        var clamped = Math.Clamp(linear, 0f, 1f);
        return clamped <= 0.0031308f ? clamped * 12.92f : 1.055f * MathF.Pow(clamped, 1f / 2.4f) - 0.055f;
    }
}

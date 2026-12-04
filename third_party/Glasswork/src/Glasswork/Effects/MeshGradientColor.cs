using System;
using System.Numerics;

namespace Glasswork.Effects;

internal static class MeshGradientColor
{
    // The sRGB transfer function's constants (IEC 61966-2-1).
    private const float DecodeKnee = 0.04045f;
    private const float EncodeKnee = 0.0031308f;
    private const float LinearSlope = 12.92f;
    private const float Offset = 0.055f;
    private const float Scale = 1.055f;
    private const float Gamma = 2.4f;
    private const float InverseGamma = 1f / Gamma;

    // Encoding runs once per channel of every mesh vertex, so it reads a table interpolated linearly: 4096 steps keep
    // it within 2e-5 of the exact curve (the worst is just past the knee), far under a step of eight bit colour.
    private const int EncodeSteps = 4096;
    private static readonly float[] EncodeTable = BuildEncodeTable();

    public static Vector4 Premultiplied(Color color)
    {
        var alpha = Math.Clamp(color.A, 0f, 1f);
        return new Vector4(Decode(color.R) * alpha, Decode(color.G) * alpha, Decode(color.B) * alpha, alpha);
    }

    public static Color ToColor(Vector4 premultiplied)
    {
        var alpha = premultiplied.W;
        if (!(alpha > 0f))
        {
            return Color.Transparent;
        }

        var inverse = 1f / alpha;
        return new Color(Encode(premultiplied.X * inverse), Encode(premultiplied.Y * inverse), Encode(premultiplied.Z * inverse), Math.Min(alpha, 1f));
    }

    public static float Decode(float channel)
    {
        var clamped = Math.Clamp(channel, 0f, 1f);
        return clamped <= DecodeKnee ? clamped / LinearSlope : MathF.Pow((clamped + Offset) / Scale, Gamma);
    }

    public static float Encode(float linear)
    {
        var position = (float.IsFinite(linear) ? Math.Clamp(linear, 0f, 1f) : 0f) * EncodeSteps;
        var step = Math.Min((int)position, EncodeSteps - 1);
        var lower = EncodeTable[step];
        return lower + (EncodeTable[step + 1] - lower) * (position - step);
    }

    public static float EncodeExactly(float linear)
    {
        var clamped = Math.Clamp(linear, 0f, 1f);
        return clamped <= EncodeKnee ? clamped * LinearSlope : Scale * MathF.Pow(clamped, InverseGamma) - Offset;
    }

    private static float[] BuildEncodeTable()
    {
        var table = new float[EncodeSteps + 1];
        for (var step = 0; step <= EncodeSteps; step++)
        {
            table[step] = EncodeExactly(step / (float)EncodeSteps);
        }

        return table;
    }
}

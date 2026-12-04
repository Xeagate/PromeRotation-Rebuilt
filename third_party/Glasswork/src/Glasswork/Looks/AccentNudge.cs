using System;
using System.Numerics;

namespace Glasswork;

internal static class AccentNudge
{
    private const float LightnessStep = 0.005f;
    private const int ChromaSearchSteps = 16;
    private const float GamutTolerance = 1e-5f;

    public static Color Readable(Color color, float alpha, float target, Color background, Color card)
    {
        if (Reads(color, alpha, target, background, card))
        {
            return color;
        }

        var lighter = Color.ContrastRatio(Color.White, background) >= Color.ContrastRatio(Color.Black, background);
        if (TryNudge(color, alpha, target, background, card, lighter, out var nudged))
        {
            return nudged;
        }

        if (TryNudge(color, alpha, target, background, background, lighter, out nudged))
        {
            return nudged;
        }

        return lighter ? Color.White : Color.Black;
    }

    private static bool TryNudge(Color color, float alpha, float target, Color background, Color card, bool lighter, out Color nudged)
    {
        var lab = Oklab.FromColor(color);
        var end = lighter ? 1f : 0f;
        var steps = (int)MathF.Ceiling(MathF.Abs(end - lab.L) / LightnessStep);
        for (var step = 1; step <= steps; step++)
        {
            var lightness = step == steps ? end : lab.L + (lighter ? LightnessStep : -LightnessStep) * step;
            nudged = Quantized(InGamut(lightness, lab.A, lab.B));
            if (Reads(nudged, alpha, target, background, card))
            {
                return true;
            }
        }

        nudged = default;
        return false;
    }

    private static bool Reads(Color color, float alpha, float target, Color background, Color card) =>
        Contrast(color, alpha, background) >= target && Contrast(color, alpha, card) >= target;

    private static float Contrast(Color color, float alpha, Color backdrop) =>
        Color.ContrastRatio(Color.Lerp(backdrop, color, alpha), backdrop);

    private static Color InGamut(float lightness, float greenRed, float blueYellow)
    {
        var lab = new Oklab(lightness, greenRed, blueYellow);
        if (!InRange(lab.ToLinear()))
        {
            var inside = 0f;
            var outside = 1f;
            for (var search = 0; search < ChromaSearchSteps; search++)
            {
                var middle = (inside + outside) * 0.5f;
                if (InRange(new Oklab(lightness, greenRed * middle, blueYellow * middle).ToLinear()))
                {
                    inside = middle;
                }
                else
                {
                    outside = middle;
                }
            }

            lab = new Oklab(lightness, greenRed * inside, blueYellow * inside);
        }

        return lab.ToColor();
    }

    private static bool InRange(Vector3 linear) =>
        linear.X >= -GamutTolerance && linear.X <= 1f + GamutTolerance &&
        linear.Y >= -GamutTolerance && linear.Y <= 1f + GamutTolerance &&
        linear.Z >= -GamutTolerance && linear.Z <= 1f + GamutTolerance;

    private static Color Quantized(Color color) => Color.FromAbgr(color.ToAbgr());
}

using System;

namespace Glasswork.Backend;

internal static class ShadowRings
{
    public const int MaxRings = 6;
    public const float RingSpacing = 4f;

    public static int Count(float blur) =>
        blur <= 0f ? 1 : Math.Clamp((int)MathF.Ceiling(blur / RingSpacing), 1, MaxRings);

    public static int Plan(float blur, float alpha, Span<float> inflations, Span<float> alphas)
    {
        alpha = Math.Clamp(alpha, 0f, 1f);
        if (blur <= 0f)
        {
            inflations[0] = 0f;
            alphas[0] = alpha;
            return 1;
        }

        var count = Count(blur);
        var outerComposite = 0f;
        for (var ring = count; ring >= 1; ring--)
        {
            var composite = alpha * Falloff((ring - 0.5f) / count);
            alphas[ring - 1] = 1f - (1f - composite) / (1f - outerComposite);
            inflations[ring - 1] = blur * ring / count;
            outerComposite = composite;
        }

        return count;
    }

    public static float Falloff(float distance)
    {
        var remaining = 1f - Math.Clamp(distance, 0f, 1f);
        return remaining * remaining;
    }

    public static float Composite(ReadOnlySpan<float> alphas, int innermostRing)
    {
        var uncovered = 1f;
        for (var ring = innermostRing; ring < alphas.Length; ring++)
        {
            uncovered *= 1f - alphas[ring];
        }

        return 1f - uncovered;
    }
}

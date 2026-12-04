using System;

namespace Glasswork.Effects;

/// <summary>
/// Snow crystals grown, not drawn. Plates and dendrites grow on a hexagonal grid under Reiter's local cellular model
/// (vapour that diffuses, cells that freeze where they collect enough of it), so the branches, side branches and
/// ridges come out of the growth rather than a template; needles and capped columns, which grow along the crystal's
/// axis and so out of the plane a flat model sees, come from the habit's own proportions, seen side on. Each habit has
/// a few variants grown under slightly different skies. <see cref="Render"/> rasterises one at any size with area
/// sampling, so a small sprite is the crystal filtered down rather than a few sharp pixels that shimmer as it moves.
/// </summary>
public static class SnowCrystal
{
    /// <summary>The variants each habit grows; <see cref="Render"/> wraps a larger variant number around.</summary>
    public const int Variants = 3;

    private const int GrowthRadius = 40;
    private const int GrowthMargin = 3;
    private const int MaxGrowthSteps = 12000;
    private const float Diffusion = 1f;
    private const float RootThreeOverTwo = 0.8660254f;
    private const float MinimumTone = 0.4f;
    private const float ToneShare = 0.42f;
    private const float RimShare = 0.18f;

    // Background vapour and vapour gain for each variant, found by growing a sweep and keeping what reads as the habit:
    // high vapour with little gain branches into dendrites, low vapour with more gain fills plates whose spokes ridge.
    private static readonly (float Beta, float Gamma)[] DendriteSkies = [(0.65f, 0.0001f), (0.5f, 0.0005f), (0.4f, 0.0001f)];
    private static readonly (float Beta, float Gamma)[] PlateSkies = [(0.08f, 0.02f), (0.15f, 0.005f), (0.1f, 0.01f)];

    /// <summary>
    /// The habit a crystal grows into at <paramref name="temperatureCelsius"/> and <paramref name="supersaturation"/>
    /// (0 at saturation over ice, 1 for the wettest cloud), after the classic morphology diagram: plates just below
    /// freezing, needles from -4 to -10 °C (stubby capped columns where the air is drier), plates again from -10 to
    /// -22 °C that branch into dendrites past half the supersaturation, and capped columns below -22 °C.
    /// </summary>
    public static SnowCrystalHabit HabitFor(float temperatureCelsius, float supersaturation)
    {
        var wet = supersaturation > 0.5f;
        if (temperatureCelsius > -4f)
        {
            return SnowCrystalHabit.SectoredPlate;
        }

        if (temperatureCelsius > -10f)
        {
            return supersaturation > 0.25f ? SnowCrystalHabit.Needle : SnowCrystalHabit.CappedColumn;
        }

        if (temperatureCelsius > -22f)
        {
            return wet ? SnowCrystalHabit.Dendrite : SnowCrystalHabit.SectoredPlate;
        }

        return SnowCrystalHabit.CappedColumn;
    }

    /// <summary>
    /// Grows <paramref name="variant"/> of <paramref name="habit"/> and writes its coverage into
    /// <paramref name="alpha"/>, <paramref name="size"/> by <paramref name="size"/> values from 0 to 1 in rows, the
    /// crystal centred with a pixel of clear border. The same arguments always write the same values. A plate grows
    /// in tens of milliseconds, so render once and keep the result; <see cref="SnowAtlas.Build"/> does that for a set.
    /// </summary>
    public static void Render(SnowCrystalHabit habit, int variant, int size, Span<float> alpha)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 4);
        if (alpha.Length < size * size)
        {
            throw new ArgumentException($"A {size} pixel crystal needs {size * size} values; the span holds {alpha.Length}.", nameof(alpha));
        }

        if (IsPlate(habit))
        {
            var growth = Grow(habit, variant);
            RasterizePlate(growth, size, alpha);
            return;
        }

        RasterizeColumn(habit, Wrap(variant), size, alpha);
    }

    internal static bool IsPlate(SnowCrystalHabit habit) => habit is SnowCrystalHabit.Dendrite or SnowCrystalHabit.SectoredPlate;

    internal static SnowCrystalGrowth Grow(SnowCrystalHabit habit, int variant)
    {
        var skies = habit == SnowCrystalHabit.Dendrite ? DendriteSkies : PlateSkies;
        var (beta, gamma) = skies[Wrap(variant)];
        var growth = new SnowCrystalGrowth(GrowthRadius);
        growth.Grow(Diffusion, beta, gamma, GrowthRadius - GrowthMargin, MaxGrowthSteps);
        return growth;
    }

    internal static void RasterizePlate(SnowCrystalGrowth growth, int size, Span<float> alpha)
    {
        var reach = MathF.Max(growth.CrystalRadius, 1) + 0.5f;
        var richest = RichestWater(growth);
        var samples = Samples(size);
        var half = size * 0.5f;
        var cellsPerPixel = reach / (half - 1f);
        var inverseSamples = 1f / (samples * samples);
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var sum = 0f;
                for (var subY = 0; subY < samples; subY++)
                {
                    for (var subX = 0; subX < samples; subX++)
                    {
                        var modelX = (x + (subX + 0.5f) / samples - half) * cellsPerPixel;
                        var modelY = (y + (subY + 0.5f) / samples - half) * cellsPerPixel;
                        sum += PlateShade(growth, modelX, modelY, richest);
                    }
                }

                alpha[y * size + x] = Legible(sum * inverseSamples, size);
            }
        }
    }

    internal static void RasterizeColumn(SnowCrystalHabit habit, int variant, int size, Span<float> alpha)
    {
        var samples = Samples(size);
        var half = size * 0.5f;
        var inverseRadius = 1f / (half - 1f);
        var inverseSamples = 1f / (samples * samples);
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var sum = 0f;
                for (var subY = 0; subY < samples; subY++)
                {
                    for (var subX = 0; subX < samples; subX++)
                    {
                        var across = (x + (subX + 0.5f) / samples - half) * inverseRadius;
                        var down = (y + (subY + 0.5f) / samples - half) * inverseRadius;
                        sum += habit == SnowCrystalHabit.Needle ? NeedleShade(variant, across, down) : CappedColumnShade(variant, across, down);
                    }
                }

                alpha[y * size + x] = Legible(sum * inverseSamples, size);
            }
        }
    }

    private static int Wrap(int variant) => ((variant % Variants) + Variants) % Variants;

    // Finer sampling for smaller sprites: every sprite averages about the same number of model cells per pixel.
    private static int Samples(int size) => size switch
    {
        <= 8 => 8,
        <= 16 => 6,
        <= 32 => 4,
        _ => 3,
    };

    // A thin arm averaged into an eight pixel sprite keeps a quarter of its alpha and vanishes; lifting the small
    // sizes' coverage keeps a tiny flake a star rather than a smudge.
    private static float Legible(float coverage, int size) => size <= 16 ? MathF.Pow(Math.Clamp(coverage, 0f, 1f), size <= 8 ? 0.6f : 0.8f) : Math.Clamp(coverage, 0f, 1f);

    private static float RichestWater(SnowCrystalGrowth growth)
    {
        var richest = 1.0001f;
        var radius = growth.Radius;
        for (var row = -radius; row <= radius; row++)
        {
            for (var column = -radius; column <= radius; column++)
            {
                if (growth.IsFrozen(column, row))
                {
                    richest = MathF.Max(richest, growth.Water(column, row));
                }
            }
        }

        return richest;
    }

    // Ice that gathered more water than its neighbours is thicker and brighter, which is what draws the ridges along a
    // plate's spokes; a frozen cell beside open air is the crystal's rim, which catches the light.
    private static float PlateShade(SnowCrystalGrowth growth, float modelX, float modelY, float richest)
    {
        var row = modelY / RootThreeOverTwo;
        var column = modelX - row * 0.5f;
        RoundHex(column, row, out var cellColumn, out var cellRow);
        if (!growth.IsFrozen(cellColumn, cellRow))
        {
            return 0f;
        }

        var tone = Math.Clamp((growth.Water(cellColumn, cellRow) - 1f) / (richest - 1f), 0f, 1f);
        var rim = IsRim(growth, cellColumn, cellRow) ? 1f : 0f;
        return MinimumTone + ToneShare * tone + RimShare * rim;
    }

    private static bool IsRim(SnowCrystalGrowth growth, int column, int row) =>
        !growth.IsFrozen(column + 1, row) || !growth.IsFrozen(column - 1, row) || !growth.IsFrozen(column, row + 1) ||
        !growth.IsFrozen(column, row - 1) || !growth.IsFrozen(column + 1, row - 1) || !growth.IsFrozen(column - 1, row + 1);

    private static void RoundHex(float column, float row, out int roundedColumn, out int roundedRow)
    {
        var third = -column - row;
        var nearColumn = MathF.Round(column);
        var nearRow = MathF.Round(row);
        var nearThird = MathF.Round(third);
        var columnError = MathF.Abs(nearColumn - column);
        var rowError = MathF.Abs(nearRow - row);
        var thirdError = MathF.Abs(nearThird - third);
        if (columnError > rowError && columnError > thirdError)
        {
            nearColumn = -nearRow - nearThird;
        }
        else if (rowError > thirdError)
        {
            nearRow = -nearColumn - nearThird;
        }

        roundedColumn = (int)nearColumn;
        roundedRow = (int)nearRow;
    }

    // A needle is a long hollow prism: bright walls either side of a darker core. The second variant is the common
    // pair crossing near one end, the third a shorter, stouter needle.
    private static float NeedleShade(int variant, float across, float down)
    {
        var shade = Needle(across, down, variant == 2 ? 0.7f : 0.92f, variant == 2 ? 0.1f : 0.07f);
        if (variant != 1)
        {
            return shade;
        }

        const float CrossingTurn = 0.38f;
        var (sine, cosine) = MathF.SinCos(CrossingTurn);
        var turnedAcross = across * cosine - (down - 0.35f) * sine;
        var turnedDown = across * sine + (down - 0.35f) * cosine + 0.2f;
        return MathF.Max(shade, Needle(turnedAcross, turnedDown, 0.7f, 0.06f));
    }

    private static float Needle(float across, float down, float halfLength, float halfWidth)
    {
        var along = MathF.Abs(down) / halfLength;
        if (along > 1f)
        {
            return 0f;
        }

        var width = halfWidth * (1f - 0.5f * along * along);
        var side = MathF.Abs(across) / width;
        if (side > 1f)
        {
            return 0f;
        }

        return 0.6f + 0.4f * side * side;
    }

    // A capped column seen side on: a hexagonal column with two facet lines down its faces, and at each end a hexagonal
    // plate seen nearly edge on, so it reads as a flattened hexagon wider than the column. The variants tilt the caps
    // further toward the eye.
    private static float CappedColumnShade(int variant, float across, float down)
    {
        var tilt = variant switch
        {
            1 => 0.24f,
            2 => 0.18f,
            _ => 0.13f,
        };
        var columnHalfWidth = variant == 2 ? 0.26f : 0.2f;
        var columnHalfLength = 0.46f;
        var shade = 0f;
        if (MathF.Abs(across) <= columnHalfWidth && MathF.Abs(down) <= columnHalfLength)
        {
            var face = MathF.Abs(across) / columnHalfWidth;
            shade = face > 0.62f ? 0.85f : 0.62f;
        }

        var capOffset = columnHalfLength + tilt * 0.4f;
        shade = MathF.Max(shade, Cap(across, down - capOffset, tilt));
        return MathF.Max(shade, Cap(across, down + capOffset, tilt));
    }

    private static float Cap(float across, float down, float tilt)
    {
        const float CapRadius = 0.8f;
        var flattened = down / tilt * CapRadius;
        var x = MathF.Abs(across);
        var y = MathF.Abs(flattened);
        var edge = MathF.Max(x * RootThreeOverTwo + y * 0.5f, y) / (CapRadius * RootThreeOverTwo);
        if (edge > 1f)
        {
            return 0f;
        }

        return edge > 0.82f ? 0.95f : 0.7f;
    }
}

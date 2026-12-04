using System;
using System.Numerics;

namespace Glasswork.Effects;

/// <summary>
/// The sprite sheet winter effects draw from: <see cref="CrystalCount"/> grown snow crystals (three dendrites, two
/// sectored plates, two needles and a capped column) each rasterised at four sizes (64, 32, 16 and 8 pixels), a bokeh
/// disc for out-of-focus flakes and a soft glow for lights, in one <see cref="Size"/> pixel square of white texels
/// whose alpha is the coverage. A sprite is drawn from the smallest level at least as large as it shows
/// (<see cref="LevelFor"/>), so the texture is never shrunk more than twice and small flakes do not shimmer, which a
/// texture without mipmaps would. <see cref="Build"/> writes the pixels; the backend uploads them once per device.
/// </summary>
public static class SnowAtlas
{
    /// <summary>The atlas's width and height in pixels.</summary>
    public const int Size = 256;

    /// <summary>Bytes per pixel: red, green, blue and alpha.</summary>
    public const int BytesPerPixel = 4;

    /// <summary>The bytes <see cref="Build"/> writes.</summary>
    public const int ByteCount = Size * Size * BytesPerPixel;

    /// <summary>The crystals each level holds.</summary>
    public const int CrystalCount = 8;

    /// <summary>The sizes each crystal is rasterised at.</summary>
    public const int LevelCount = 4;

    /// <summary>The bokeh and glow sprites' size in pixels.</summary>
    public const int SoftSpriteSize = 64;

    private const int LargestLevel = 64;
    private const int LargeColumns = 4;
    private const int SecondLevelTop = 128;
    private const int SmallLevelsTop = 160;
    private const int SmallestLevelLeft = 128;
    private const int SoftSpritesTop = 176;
    private const byte White = 255;

    // Bokeh: a disc that dims a little inward from a brighter rim, the look of a flake far out of focus.
    private const float BokehCentre = 0.3f;
    private const float BokehInner = 0.22f;
    private const float BokehRim = 0.38f;
    private const float BokehRimStart = 0.72f;
    private const float BokehRimPeak = 0.86f;

    // Glow: a Gaussian falloff, eased to exactly nothing at the sprite's edge so the quad's border never shows.
    private const float GlowFalloff = 4.5f;

    private static readonly SnowCrystalHabit[] Habits =
    [
        SnowCrystalHabit.Dendrite, SnowCrystalHabit.Dendrite, SnowCrystalHabit.Dendrite, SnowCrystalHabit.SectoredPlate,
        SnowCrystalHabit.SectoredPlate, SnowCrystalHabit.Needle, SnowCrystalHabit.Needle, SnowCrystalHabit.CappedColumn,
    ];

    private static readonly int[] HabitVariants = [0, 1, 2, 0, 1, 0, 1, 0];

    /// <summary>The size of a crystal at <paramref name="level"/> in pixels: 64, 32, 16 or 8 for levels 0 to 3.</summary>
    public static int LevelSize(int level) => LargestLevel >> Math.Clamp(level, 0, LevelCount - 1);

    /// <summary>The level to draw a sprite <paramref name="pixels"/> across from: the smallest whose size is at least that, or level 0 past 64.</summary>
    public static int LevelFor(float pixels)
    {
        for (var level = LevelCount - 1; level > 0; level--)
        {
            if (pixels <= LevelSize(level))
            {
                return level;
            }
        }

        return 0;
    }

    /// <summary>The habit of crystal <paramref name="crystal"/> (wrapped into 0 to <see cref="CrystalCount"/> - 1).</summary>
    public static SnowCrystalHabit HabitOf(int crystal) => Habits[Wrap(crystal)];

    /// <summary>Where crystal <paramref name="crystal"/> at <paramref name="level"/> lies in the atlas, in pixels.</summary>
    public static Rect Crystal(int crystal, int level)
    {
        var index = Wrap(crystal);
        var clamped = Math.Clamp(level, 0, LevelCount - 1);
        var size = LevelSize(clamped);
        var min = clamped switch
        {
            0 => new Vector2(index % LargeColumns * size, index / LargeColumns * size),
            1 => new Vector2(index * size, SecondLevelTop),
            2 => new Vector2(index * size, SmallLevelsTop),
            _ => new Vector2(SmallestLevelLeft + index * size, SmallLevelsTop),
        };
        return Rect.FromSize(min, new Vector2(size));
    }

    /// <summary>Where the bokeh disc lies in the atlas, in pixels.</summary>
    public static Rect Bokeh => Rect.FromSize(new Vector2(0f, SoftSpritesTop), new Vector2(SoftSpriteSize));

    /// <summary>Where the soft glow lies in the atlas, in pixels.</summary>
    public static Rect Glow => Rect.FromSize(new Vector2(SoftSpriteSize, SoftSpritesTop), new Vector2(SoftSpriteSize));

    /// <summary>The texture coordinates of a pixel rect of the atlas, 0 to 1.</summary>
    public static Rect Uv(Rect pixels) => new(pixels.Min / Size, pixels.Max / Size);

    /// <summary>
    /// Writes the atlas into <paramref name="rgba"/>, <see cref="ByteCount"/> bytes in rows of red, green, blue and
    /// alpha: white texels whose alpha is each sprite's coverage, clear everywhere else. It grows every crystal, which
    /// takes a few hundred milliseconds, so the backend runs it once per process off the draw thread. The same call
    /// always writes the same bytes.
    /// </summary>
    public static void Build(Span<byte> rgba)
    {
        if (rgba.Length < ByteCount)
        {
            throw new ArgumentException($"The atlas needs {ByteCount} bytes; the span holds {rgba.Length}.", nameof(rgba));
        }

        for (var offset = 0; offset < ByteCount; offset += BytesPerPixel)
        {
            rgba[offset] = White;
            rgba[offset + 1] = White;
            rgba[offset + 2] = White;
            rgba[offset + 3] = 0;
        }

        var alpha = new float[LargestLevel * LargestLevel];
        for (var crystal = 0; crystal < CrystalCount; crystal++)
        {
            var habit = Habits[crystal];
            var growth = SnowCrystal.IsPlate(habit) ? SnowCrystal.Grow(habit, HabitVariants[crystal]) : null;
            for (var level = 0; level < LevelCount; level++)
            {
                var size = LevelSize(level);
                if (growth != null)
                {
                    SnowCrystal.RasterizePlate(growth, size, alpha);
                }
                else
                {
                    SnowCrystal.RasterizeColumn(habit, HabitVariants[crystal], size, alpha);
                }

                Blit(rgba, Crystal(crystal, level), alpha);
            }
        }

        SoftSprite(rgba, Bokeh, BokehAlpha);
        SoftSprite(rgba, Glow, GlowAlpha);
    }

    internal static float BokehAlpha(float distance)
    {
        if (distance >= 1f)
        {
            return 0f;
        }

        if (distance < BokehRimStart)
        {
            return BokehCentre + (BokehInner - BokehCentre) * (distance / BokehRimStart);
        }

        if (distance < BokehRimPeak)
        {
            return BokehInner + (BokehRim - BokehInner) * SmoothStep((distance - BokehRimStart) / (BokehRimPeak - BokehRimStart));
        }

        return BokehRim * (1f - SmoothStep((distance - BokehRimPeak) / (1f - BokehRimPeak)));
    }

    internal static float GlowAlpha(float distance)
    {
        if (distance >= 1f)
        {
            return 0f;
        }

        var edge = 1f - distance;
        return MathF.Exp(-GlowFalloff * distance * distance) * SmoothStep(edge * 4f);
    }

    private static int Wrap(int crystal) => ((crystal % CrystalCount) + CrystalCount) % CrystalCount;

    private static float SmoothStep(float value)
    {
        var clamped = Math.Clamp(value, 0f, 1f);
        return clamped * clamped * (3f - 2f * clamped);
    }

    private static void Blit(Span<byte> rgba, Rect target, ReadOnlySpan<float> alpha)
    {
        var size = (int)target.Width;
        var left = (int)target.Min.X;
        var top = (int)target.Min.Y;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                Write(rgba, left + x, top + y, alpha[y * size + x]);
            }
        }
    }

    private static void SoftSprite(Span<byte> rgba, Rect target, Func<float, float> profile)
    {
        var size = (int)target.Width;
        var left = (int)target.Min.X;
        var top = (int)target.Min.Y;
        var half = size * 0.5f;
        var inverseRadius = 1f / (half - 1f);
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var offset = new Vector2(x + 0.5f - half, y + 0.5f - half);
                Write(rgba, left + x, top + y, profile(offset.Length() * inverseRadius));
            }
        }
    }

    private static void Write(Span<byte> rgba, int x, int y, float alpha)
    {
        var offset = (y * Size + x) * BytesPerPixel;
        rgba[offset] = White;
        rgba[offset + 1] = White;
        rgba[offset + 2] = White;
        rgba[offset + 3] = (byte)MathF.Round(Math.Clamp(alpha, 0f, 1f) * White);
    }
}

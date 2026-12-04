using System;

namespace Glasswork.Themes;

/// <summary>
/// Accent colours read from an image, for a Look re-derived around one of them: the vivid, distinct colours a picture
/// is made of, the ones that cover most of it and are most saturated first. Greys, near blacks and near whites never
/// make an accent, so a photo of a grey street with a red door yields the red.
/// </summary>
public static class AccentPalette
{
    internal const int MaxCells = 64;
    internal const float MinimumChroma = 0.04f;
    internal const float MinimumLightness = 0.2f;
    internal const float MaximumLightness = 0.95f;
    internal const float MergeDistance = 0.1f;

    private const int BytesPerPixel = 4;
    private const int HueBins = 24;
    private const int ChromaBins = 4;
    private const int LightnessBins = 3;
    private const int Bins = HueBins * ChromaBins * LightnessBins;
    private const int WeightField = 0;
    private const int LightnessField = 1;
    private const int GreenRedField = 2;
    private const int BlueYellowField = 3;
    private const int Fields = 4;
    private const float ByteScale = 1f / 255f;
    private const float SecondChromaBand = 0.08f;
    private const float ThirdChromaBand = 0.13f;
    private const float FourthChromaBand = 0.19f;
    private const float SecondLightnessBand = 0.5f;
    private const float ThirdLightnessBand = 0.75f;

    private static readonly float[] LinearByByte = BuildLinearTable();

    /// <summary>
    /// The most vivid of <paramref name="colors"/> by Oklab chroma, made opaque, when it holds at least 0.04 chroma and
    /// sits between near black and near white, as an accent read from an image must: a style's control colours give its
    /// accent this way, and a style of greys gives none. Allocates nothing.
    /// </summary>
    /// <param name="colors">The candidates, as a style's check mark, slider grab, active button and active tab colours.</param>
    /// <param name="accent">The most vivid candidate, opaque, or the default when none is vivid.</param>
    /// <returns>True when a candidate is vivid enough to be an accent.</returns>
    public static bool TryMostVivid(ReadOnlySpan<Color> colors, out Color accent)
    {
        accent = default;
        var best = MinimumChroma;
        var found = false;
        for (var index = 0; index < colors.Length; index++)
        {
            var lab = Oklab.FromColor(colors[index]);
            if (lab.Chroma < best || lab.L < MinimumLightness || lab.L > MaximumLightness)
            {
                continue;
            }

            best = lab.Chroma;
            accent = colors[index].WithAlpha(1f);
            found = true;
        }

        return found;
    }

    /// <summary>
    /// Writes up to <paramref name="accents"/>.Length vivid, distinct colours from an RGBA8 image, ranked by how much of
    /// the image each covers times its chroma. The image is box filtered down to at most 64 by 64 cells in linear light
    /// (transparent pixels count for nothing), each cell is placed in a fixed grid of Oklab hue, chroma and lightness
    /// bins, cells under 0.04 chroma or near black or white are dropped, and bins closer than 0.1 in Oklab merge into
    /// the heavier one. Allocates nothing; the cost is one pass over the pixels, so call it off the draw thread for a
    /// large image.
    /// </summary>
    /// <param name="rgba">The pixels, four bytes each (red, green, blue, alpha), rows top to bottom with no padding.</param>
    /// <param name="width">The image width in pixels.</param>
    /// <param name="height">The image height in pixels.</param>
    /// <param name="accents">Where the colours go, opaque, the strongest first.</param>
    /// <returns>How many colours it wrote: 0 for an image of greys, or an empty size or span.</returns>
    /// <exception cref="ArgumentException"><paramref name="rgba"/> is shorter than <paramref name="width"/> times <paramref name="height"/> pixels.</exception>
    public static int FromPixels(ReadOnlySpan<byte> rgba, int width, int height, Span<Color> accents)
    {
        if (width <= 0 || height <= 0 || accents.IsEmpty)
        {
            return 0;
        }

        if ((long)width * height * BytesPerPixel > rgba.Length)
        {
            throw new ArgumentException("The pixel data is smaller than the image size.", nameof(rgba));
        }

        Span<float> bins = stackalloc float[Bins * Fields];
        Accumulate(rgba, width, height, bins);
        Span<int> order = stackalloc int[Bins];
        var candidates = SortByWeight(bins, order);
        Span<float> clusters = stackalloc float[Bins * Fields];
        var clusterCount = Cluster(bins, order[..candidates], clusters);
        return Rank(clusters, clusterCount, accents);
    }

    private static void Accumulate(ReadOnlySpan<byte> rgba, int width, int height, Span<float> bins)
    {
        var columns = Math.Min(width, MaxCells);
        var rows = Math.Min(height, MaxCells);
        var area = (float)width * height;
        for (var row = 0; row < rows; row++)
        {
            var top = (int)((long)row * height / rows);
            var bottom = (int)((long)(row + 1) * height / rows);
            for (var column = 0; column < columns; column++)
            {
                var left = (int)((long)column * width / columns);
                var right = (int)((long)(column + 1) * width / columns);
                AddCell(rgba, width, left, top, right, bottom, area, bins);
            }
        }
    }

    private static void AddCell(ReadOnlySpan<byte> rgba, int width, int left, int top, int right, int bottom, float area, Span<float> bins)
    {
        var red = 0f;
        var green = 0f;
        var blue = 0f;
        var opacity = 0f;
        var linear = LinearByByte;
        for (var pixelRow = top; pixelRow < bottom; pixelRow++)
        {
            var line = rgba.Slice((pixelRow * width + left) * BytesPerPixel, (right - left) * BytesPerPixel);
            for (var offset = 0; offset < line.Length; offset += BytesPerPixel)
            {
                var alpha = line[offset + 3] * ByteScale;
                red += linear[line[offset]] * alpha;
                green += linear[line[offset + 1]] * alpha;
                blue += linear[line[offset + 2]] * alpha;
                opacity += alpha;
            }
        }

        if (opacity <= 0f)
        {
            return;
        }

        var color = Oklab.FromLinear(red / opacity, green / opacity, blue / opacity);
        var chroma = color.Chroma;
        if (chroma < MinimumChroma || color.L < MinimumLightness || color.L > MaximumLightness)
        {
            return;
        }

        var weight = opacity / area;
        var bin = BinOf(in color, chroma) * Fields;
        bins[bin + WeightField] += weight;
        bins[bin + LightnessField] += color.L * weight;
        bins[bin + GreenRedField] += color.A * weight;
        bins[bin + BlueYellowField] += color.B * weight;
    }

    private static int BinOf(in Oklab color, float chroma)
    {
        var turn = (color.Hue + MathF.PI) / (2f * MathF.PI);
        var hue = Math.Clamp((int)(turn * HueBins), 0, HueBins - 1);
        var band = chroma < SecondChromaBand ? 0 : chroma < ThirdChromaBand ? 1 : chroma < FourthChromaBand ? 2 : 3;
        var lightness = color.L < SecondLightnessBand ? 0 : color.L < ThirdLightnessBand ? 1 : 2;
        return (hue * ChromaBins + band) * LightnessBins + lightness;
    }

    private static int SortByWeight(ReadOnlySpan<float> bins, Span<int> order)
    {
        var count = 0;
        for (var bin = 0; bin < Bins; bin++)
        {
            var weight = bins[bin * Fields + WeightField];
            if (weight <= 0f)
            {
                continue;
            }

            var position = count;
            while (position > 0 && bins[order[position - 1] * Fields + WeightField] < weight)
            {
                order[position] = order[position - 1];
                position--;
            }

            order[position] = bin;
            count++;
        }

        return count;
    }

    private static int Cluster(ReadOnlySpan<float> bins, ReadOnlySpan<int> order, Span<float> clusters)
    {
        var count = 0;
        for (var index = 0; index < order.Length; index++)
        {
            var bin = order[index] * Fields;
            var weight = bins[bin + WeightField];
            var mean = new Oklab(bins[bin + LightnessField] / weight, bins[bin + GreenRedField] / weight, bins[bin + BlueYellowField] / weight);
            var nearest = Nearest(clusters, count, in mean);
            if (nearest >= 0)
            {
                clusters[nearest * Fields + WeightField] += weight;
                continue;
            }

            var cluster = count * Fields;
            clusters[cluster + WeightField] = weight;
            clusters[cluster + LightnessField] = mean.L;
            clusters[cluster + GreenRedField] = mean.A;
            clusters[cluster + BlueYellowField] = mean.B;
            count++;
        }

        return count;
    }

    private static int Nearest(ReadOnlySpan<float> clusters, int count, in Oklab color)
    {
        var nearest = -1;
        var nearestDistance = MergeDistance;
        for (var cluster = 0; cluster < count; cluster++)
        {
            var distance = Oklab.Distance(in color, Seed(clusters, cluster));
            if (distance >= nearestDistance)
            {
                continue;
            }

            nearest = cluster;
            nearestDistance = distance;
        }

        return nearest;
    }

    private static int Rank(Span<float> clusters, int count, Span<Color> accents)
    {
        var written = Math.Min(count, accents.Length);
        for (var slot = 0; slot < written; slot++)
        {
            var best = 0;
            var bestScore = -1f;
            for (var cluster = 0; cluster < count; cluster++)
            {
                var weight = clusters[cluster * Fields + WeightField];
                var score = weight < 0f ? -1f : weight * Seed(clusters, cluster).Chroma;
                if (score <= bestScore)
                {
                    continue;
                }

                best = cluster;
                bestScore = score;
            }

            accents[slot] = Seed(clusters, best).ToColor();
            clusters[best * Fields + WeightField] = -1f;
        }

        return written;
    }

    private static Oklab Seed(ReadOnlySpan<float> clusters, int cluster)
    {
        var start = cluster * Fields;
        return new Oklab(clusters[start + LightnessField], clusters[start + GreenRedField], clusters[start + BlueYellowField]);
    }

    private static float[] BuildLinearTable()
    {
        var table = new float[256];
        for (var value = 0; value < table.Length; value++)
        {
            table[value] = Oklab.Decode(value * ByteScale);
        }

        return table;
    }
}

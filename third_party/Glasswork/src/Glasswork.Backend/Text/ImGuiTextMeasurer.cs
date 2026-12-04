using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

internal sealed class ImGuiTextMeasurer : ITextMeasurer
{
    private const float NoLimit = float.MaxValue;

    private readonly TextMeasureCache cache;
    private ImFontPtr font;
    private nint fontHandle;
    private int generation;

    public ImGuiTextMeasurer(TextMeasureCache cache)
    {
        ArgumentNullException.ThrowIfNull(cache);
        this.cache = cache;
    }

    public ImFontPtr Font => font;

    public float SizePixels { get; private set; }

    public float Height { get; private set; }

    public unsafe void Configure(ImFontPtr font, float sizePixels, float lineHeight, int generation)
    {
        this.font = font;
        fontHandle = (nint)font.Handle;
        SizePixels = sizePixels;
        Height = lineHeight;
        this.generation = generation;
    }

    public float Width(ReadOnlySpan<char> text) => Measure(text, 0f).X;

    public Vector2 Measure(ReadOnlySpan<char> text, float wrapWidth)
    {
        if (text.IsEmpty)
        {
            return new Vector2(0f, SizePixels);
        }

        var bucket = TextPlacement.WidthBucket(wrapWidth);
        var key = new TextMeasureKey(TextHash.Compute(text), text.Length, fontHandle, SizePixels, bucket, generation);
        if (cache.TryGet(in key, out var size))
        {
            return size;
        }

        size = ImGui.CalcTextSizeA(font, SizePixels, NoLimit, bucket, text, out _);
        cache.Set(in key, size);
        return size;
    }
}

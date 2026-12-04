using System;
using System.Numerics;

namespace Glasswork.Backend;

internal struct ContentContainer
{
    public uint Id;
    public nint DrawList;
    public bool IsRoot;
    public int ChainDepth;
    public float Left;
    public float Top;
    public float Width;
    public float ContentTop;
    public float HorizontalPadding;
    public float VerticalPadding;
    public float Radius;
    public MaterialSpec Material;
    public float SavedWorkRight;
    public float SavedContentRight;
    public float LastRowBottom;
    public int FooterLength;
    public bool Skipped;
}

internal sealed class ContentContainerStack
{
    public const int MaxDepth = 8;
    public const int BackgroundChannels = 4;
    public const int ContentChannel = BackgroundChannels;
    public const int ChannelCount = BackgroundChannels + 1;
    public const int FooterCapacity = 512;

    private readonly ContentContainer[] containers = new ContentContainer[MaxDepth];
    private readonly char[][] footers = new char[MaxDepth][];
    private int depth;
    private int overflow;

    public ContentContainerStack()
    {
        for (var index = 0; index < MaxDepth; index++)
        {
            footers[index] = new char[FooterCapacity];
        }
    }

    public bool IsEmpty => depth == 0;

    public int Depth => depth;

    public ref ContentContainer Current => ref containers[depth - 1];

    public ref ContentContainer Parent => ref containers[depth - 2];

    public Span<char> CurrentFooter => footers[depth - 1];

    public bool TryBegin()
    {
        if (depth >= MaxDepth)
        {
            overflow++;
            return false;
        }

        containers[depth] = default;
        containers[depth].LastRowBottom = float.NaN;
        depth++;
        return true;
    }

    public bool TryClose()
    {
        if (overflow > 0)
        {
            overflow--;
            return false;
        }

        return depth > 0;
    }

    public void Pop()
    {
        if (depth > 0)
        {
            depth--;
        }
    }
}

internal static class ContentRowMemory
{
    public static Vector2 Recall(in WidgetMotion memory) => new(memory.Value.Current, memory.Press.Current);

    public static void Remember(ref WidgetMotion memory, Vector2 size)
    {
        memory.Value.Snap(size.X);
        memory.Press.Snap(WholeHeight(memory.Press.Current, size.Y));
    }

    // ImGui truncates the line below an item, so content placed at a fractional y measures up to a pixel short; a
    // height kept while the measurement stays within its last pixel stops that from feeding back into the next placement.
    public static float WholeHeight(float remembered, float measured) =>
        measured <= remembered && measured > remembered - 1f ? remembered : MathF.Ceiling(measured);

    public static float TrailingTop(float rowTop, float rowHeight, float trailingHeight) =>
        MathF.Round(rowTop + MathF.Max(0f, (rowHeight - trailingHeight) * 0.5f), MidpointRounding.AwayFromZero);
}

internal static class ContentHeightMemory
{
    public static float Recall(in WidgetMotion memory) => memory.Value.Current;

    public static void Remember(ref WidgetMotion memory, float height) => memory.Value.Snap(MathF.Max(0f, height));
}

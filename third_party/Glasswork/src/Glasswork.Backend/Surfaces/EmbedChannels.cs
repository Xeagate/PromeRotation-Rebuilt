using System;

namespace Glasswork.Backend.Surfaces;

internal readonly struct EmbedChannels
{
    public const int Headroom = 4;
    public const int MaxEmbeds = 32;

    public EmbedChannels(int lastFrameEmbeds)
    {
        Capacity = Math.Clamp(lastFrameEmbeds + Headroom, Headroom, MaxEmbeds);
    }

    public int Capacity { get; }

    public int Count => 2 * Capacity + 1;

    public int Top => 2 * Capacity;

    public int ForEmbed(int index) => index >= 0 && index < Capacity ? 2 * index + 1 : Top;

    public int AfterMarkers(int markers) => 2 * Math.Clamp(markers, 0, Capacity);
}

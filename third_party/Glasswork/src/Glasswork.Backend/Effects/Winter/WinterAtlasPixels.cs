using System;
using System.Threading.Tasks;
using Glasswork.Effects;

namespace Glasswork.Backend.Effects;

// The snow atlas's pixels, grown once per process off the draw thread: growing its crystals takes a few hundred
// milliseconds, which would be a hitch on the frame snow first falls in. Every layer uploads the same bytes, and until
// they are ready the painters draw soft dots instead.
internal static class WinterAtlasPixels
{
    private static readonly object Gate = new();
    private static Task<byte[]>? building;

    public static byte[]? TryGet()
    {
        var task = Start();
        return task.IsCompletedSuccessfully ? task.Result : null;
    }

    public static byte[] Wait() => Start().GetAwaiter().GetResult();

    private static Task<byte[]> Start()
    {
        lock (Gate)
        {
            return building ??= Task.Run(Build);
        }
    }

    private static byte[] Build()
    {
        var pixels = new byte[SnowAtlas.ByteCount];
        SnowAtlas.Build(pixels);
        return pixels;
    }
}

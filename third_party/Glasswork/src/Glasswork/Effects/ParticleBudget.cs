using System;

namespace Glasswork.Effects;

/// <summary>
/// One ceiling on the particles drawn in a frame, shared by every system: the painter claims from it as it draws and
/// stops when it runs out, and a frame that wanted more than the ceiling makes the next frame's emitters spawn
/// proportionally fewer, so a screen full of effects settles under it instead of drawing a hitch. The count rolls over
/// when <see cref="BeginFrame"/> sees a new frame index; the backend's painter and <c>Gw</c> call it with
/// <c>Frame.FrameIndex</c>. Draw thread only.
/// </summary>
public static class ParticleBudget
{
    /// <summary>The ceiling a process starts with.</summary>
    public const int DefaultMaxPerFrame = 4096;

    private static int maxPerFrame = DefaultMaxPerFrame;
    private static int frame = int.MinValue;
    private static int drawn;
    private static int wanted;

    /// <summary>Particles drawn across every system in a frame; past it emission scales down and drawing stops. Never below zero.</summary>
    public static int MaxPerFrame
    {
        get => maxPerFrame;
        set => maxPerFrame = Math.Max(value, 0);
    }

    /// <summary>Particles drawn so far in the current frame.</summary>
    public static int Drawn => drawn;

    /// <summary>Particles the previous frame drew, every system together: the number a readout shows.</summary>
    public static int DrawnLastFrame { get; private set; }

    /// <summary>
    /// The share of their rate and burst counts emitters spawn this frame: 1 while the previous frame wanted no more
    /// than <see cref="MaxPerFrame"/>, the ceiling over what it wanted past it.
    /// </summary>
    public static float EmissionScale { get; private set; } = 1f;

    /// <summary>Starts a new frame's count when <paramref name="frameIndex"/> differs from the last one seen; the same index again changes nothing.</summary>
    public static void BeginFrame(int frameIndex)
    {
        if (frameIndex == frame)
        {
            return;
        }

        frame = frameIndex;
        DrawnLastFrame = drawn;
        EmissionScale = wanted > maxPerFrame ? (float)maxPerFrame / wanted : 1f;
        drawn = 0;
        wanted = 0;
    }

    /// <summary>Asks to draw <paramref name="count"/> particles and returns how many of them fit in what is left of this frame's ceiling, counting those as drawn.</summary>
    public static int Claim(int count)
    {
        if (count <= 0)
        {
            return 0;
        }

        wanted += count;
        var granted = Math.Clamp(maxPerFrame - drawn, 0, count);
        drawn += granted;
        return granted;
    }
}

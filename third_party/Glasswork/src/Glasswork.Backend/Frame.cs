using System;

namespace Glasswork.Backend;

/// <summary>
/// The ambient context every widget reads: the Look, the fonts, the glass layer, the UI scale and the frame's timing.
/// The host sets it once per frame, first thing in its draw handler, the way ImGui itself is global per frame.
/// </summary>
public static class Frame
{
    private static Look? look;
    private static IFontSource? fonts;

    /// <summary>Opens the frame's context. Call before any widget, once per frame.</summary>
    /// <param name="look">The Look widgets read tokens from.</param>
    /// <param name="fonts">The fonts text draws with.</param>
    /// <param name="glass">The glass layer materials draw through, or null for solid fills.</param>
    /// <param name="scale">The UI scale logical units are multiplied by.</param>
    /// <param name="deltaSeconds">Seconds since the previous frame, for springs.</param>
    /// <param name="frameIndex">A counter that increases every frame, for state sweeping.</param>
    public static void Begin(Look look, IFontSource fonts, GlassLayer? glass, float scale, float deltaSeconds, int frameIndex)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(fonts);
        Frame.look = look;
        Frame.fonts = fonts;
        Glass = glass;
        Scale = scale > 0f ? scale : 1f;
        DeltaSeconds = Math.Clamp(deltaSeconds, 0f, 0.1f);
        if (frameIndex != FrameIndex)
        {
            Time += DeltaSeconds;
        }

        FrameIndex = frameIndex;
        IsOpen = true;
    }

    /// <summary>Closes the frame's context; widgets drawn after this fall back to the Look they were given last.</summary>
    public static void End() => IsOpen = false;

    /// <summary>The Look widgets read tokens from.</summary>
    public static Look Look => look ?? throw new InvalidOperationException("Frame.Begin has not been called.");

    /// <summary>The fonts text draws with.</summary>
    public static IFontSource Fonts => fonts ?? throw new InvalidOperationException("Frame.Begin has not been called.");

    /// <summary>The glass layer, or null when materials fall back to solid fills.</summary>
    public static GlassLayer? Glass { get; private set; }

    /// <summary>The UI scale.</summary>
    public static float Scale { get; private set; } = 1f;

    /// <summary>Seconds since the previous frame, clamped to a tenth of a second.</summary>
    public static float DeltaSeconds { get; private set; }

    /// <summary>
    /// Seconds the frames have run, the sum of their <see cref="DeltaSeconds"/>: the clock ambient effects read (a
    /// shimmer's sweep, a mesh gradient's drift, a glow's pulse). It advances once per new <c>frameIndex</c>, so a host
    /// that opens the context again for a second window in the same frame does not run the effects twice as fast.
    /// </summary>
    public static double Time { get; private set; }

    /// <summary>The frame counter.</summary>
    public static int FrameIndex { get; private set; }

    /// <summary>True between <see cref="Begin"/> and <see cref="End"/>.</summary>
    public static bool IsOpen { get; private set; }
}

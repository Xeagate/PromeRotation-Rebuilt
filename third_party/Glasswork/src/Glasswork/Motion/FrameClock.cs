using System;

namespace Glasswork;

/// <summary>The time step every spring in a frame shares: clamped so a stall never teleports motion, smoothed so a hitch or a change of frame rate bleeds into the following frames instead of landing in one, and advanced once per frame however many windows ask.</summary>
public sealed class FrameClock
{
    /// <summary>The longest step a frame may take, in seconds; time beyond it is dropped rather than replayed.</summary>
    public const float MaxFrameSeconds = 0.1f;

    /// <summary>How far the step moves toward the measured frame time each frame; the rest carries over, so one long frame spreads across the next few.</summary>
    public const float CadenceWeight = 0.3f;

    private bool primed;

    /// <summary>The smoothed step for the current frame in seconds; zero before the first <see cref="Advance"/>.</summary>
    public float Delta { get; private set; }

    /// <summary>The sum of every <see cref="Delta"/> since the last <see cref="Reset"/>: a clock for time-driven effects.</summary>
    public double Elapsed { get; private set; }

    /// <summary>The frame index of the last <see cref="Advance"/>.</summary>
    public long Frame { get; private set; }

    /// <summary>Starts frame <paramref name="frame"/>: a repeated index leaves the clock as it is, so several windows may call it. The raw delta is clamped to <see cref="MaxFrameSeconds"/> and blended into the running cadence by <see cref="CadenceWeight"/>.</summary>
    public void Advance(long frame, float rawDeltaSeconds)
    {
        if (primed && frame == Frame)
        {
            return;
        }

        var clamped = float.IsFinite(rawDeltaSeconds) ? Math.Clamp(rawDeltaSeconds, 0f, MaxFrameSeconds) : 0f;
        Delta = primed ? Delta + (clamped - Delta) * CadenceWeight : clamped;
        Frame = frame;
        primed = true;
        Elapsed += Delta;
    }

    /// <summary>Forgets the cadence and the elapsed time, as after a long pause or a reload.</summary>
    public void Reset()
    {
        Delta = 0f;
        Elapsed = 0d;
        Frame = 0;
        primed = false;
    }
}

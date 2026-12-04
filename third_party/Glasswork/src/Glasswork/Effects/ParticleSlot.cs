using System;
using System.Numerics;

namespace Glasswork.Effects;

internal struct ParticleSlot
{
    public Vector2 Gravity;
    public float Drag;
    public float Turbulence;
    public float SizeEnd;
    public float FadeIn;
    public float FadeOut;
    public float Twinkle;
    public int StopCount;
    public int Live;
    public bool Assigned;

    public readonly bool ColorOverLife => StopCount > 0;

    public readonly bool Matches(in ParticleSpec spec, Vector2 gravity, float turbulence, ReadOnlySpan<Color> wantedStops, ReadOnlySpan<Color> ownStops)
    {
        if (!Assigned || Gravity != gravity || Drag != spec.Drag || Turbulence != turbulence || SizeEnd != spec.SizeEnd ||
            FadeIn != spec.FadeIn || FadeOut != spec.FadeOut || Twinkle != spec.Twinkle || StopCount != wantedStops.Length)
        {
            return false;
        }

        for (var stop = 0; stop < StopCount; stop++)
        {
            if (ownStops[stop] != wantedStops[stop])
            {
                return false;
            }
        }

        return true;
    }
}

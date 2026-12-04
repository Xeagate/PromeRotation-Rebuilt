using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Effects;

namespace Glasswork.Backend;

public static partial class Gw
{
    private const float ParticleFadeSeconds = 0.2f;
    private const float WarmStepSeconds = 1f / 30f;
    private const int MaxWarmSteps = 300;
    private const int OverlayCapacity = 2048;
    private const uint OverlaySeed = 0x6C8E9CF5u;

    private static readonly ParticleEmitters Emitters = new();
    private static ParticleSystem? overlay;
    private static float overlayOpacity = 1f;
    private static int overlayFrame = int.MinValue;
    private static int emittersSweptFrame = int.MinValue;

    /// <summary>
    /// Particles from an emitter kept under <paramref name="id"/>, emitting into <paramref name="area"/> (screen pixels)
    /// while <paramref name="active"/> is set, then updated by the frame's step and drawn now on the window's draw
    /// list. <see cref="EmitterKind.Area"/> spawns anywhere in the area, <see cref="EmitterKind.Stream"/> from its
    /// centre, and <see cref="EmitterKind.Burst"/> fires one burst from its centre each time <paramref name="active"/>
    /// turns on. The particles live in the area's own coordinates, so they move with it when the window scrolls; they
    /// are not clipped to it (push a clip rect around the call for that). The system is created once per id, sized
    /// from the spec's rate and lifetime with headroom and seeded by the id, so a run replays the same particles; a
    /// continuous emitter created while active starts warm, as if it had been running for one lifetime. The spec's
    /// lengths are logical units at <see cref="Frame.Scale"/>, and a spec without colours takes the Look's
    /// <c>Accent</c>. Under reduced motion nothing spawns and the live particles hold still and fade out over a fifth
    /// of a second. An emitter not drawn for a while is forgotten.
    /// </summary>
    public static void Particles(ImU8String id, Rect area, in ParticleSpec spec, EmitterKind kind = EmitterKind.Area, bool active = true)
    {
        var key = ImGui.GetID(id);
        var look = Frame.Look;
        var frame = Frame.FrameIndex;
        SweepEmittersOncePerFrame(frame);
        ref var emitter = ref Emitters.Get(key, frame);
        var needed = ParticleSystem.CapacityFor(in spec, kind);
        var fresh = emitter.System is null || emitter.System.Capacity < needed;
        if (fresh)
        {
            emitter.System = new ParticleSystem(needed, key);
        }

        var system = emitter.System!;
        system.DefaultColor = look.Accent;
        if (emitter.SteppedFrame != frame)
        {
            emitter.SteppedFrame = frame;
            ParticleBudget.BeginFrame(frame);
            var local = new Rect(Vector2.Zero, Vector2.Max(area.Size, Vector2.Zero));
            StepEmitter(ref emitter, system, in spec, kind, local, active, fresh, look.ReduceMotion);
        }

        ParticlePaint.Draw(ImGui.GetWindowDrawList(), system, area.Min, emitter.Opacity);
    }

    /// <summary>
    /// Bursts <paramref name="count"/> particles of <paramref name="spec"/> (its <see cref="ParticleSpec.BurstCount"/>
    /// when 0) from <paramref name="origin"/> in screen pixels into the frame's overlay, which <see cref="DrawEffects"/>
    /// draws over every window: the burst from a button that just succeeded, confetti across a whole screen. Nothing
    /// happens under reduced motion.
    /// </summary>
    public static void Burst(Vector2 origin, in ParticleSpec spec, int count = 0)
    {
        var look = Frame.Look;
        if (look.ReduceMotion)
        {
            return;
        }

        var system = overlay ??= new ParticleSystem(OverlayCapacity, OverlaySeed);
        system.DefaultColor = look.Accent;
        system.Burst(in spec, origin, count, Frame.Scale);
    }

    /// <summary>
    /// Updates the overlay that <see cref="Burst"/> fills and draws it on the main viewport's foreground draw list,
    /// over every window. Call it once per frame after the windows and before <see cref="DrawToasts"/>, as
    /// <c>GlassworkHost.EndFrame</c> does; a second call in the same frame does nothing. Under reduced motion the live
    /// particles hold still and fade out over a fifth of a second.
    /// </summary>
    public static void DrawEffects()
    {
        var frame = Frame.FrameIndex;
        if (overlay is null || overlay.Count == 0 || overlayFrame == frame)
        {
            return;
        }

        overlayFrame = frame;
        ParticleBudget.BeginFrame(frame);
        if (!Advance(overlay, ref overlayOpacity, Frame.Look.ReduceMotion))
        {
            return;
        }

        var viewport = ImGui.GetMainViewport();
        if (viewport.IsNull)
        {
            return;
        }

        ParticlePaint.Draw(ImGui.GetForegroundDrawList(viewport), overlay, Vector2.Zero, overlayOpacity);
    }

    /// <summary>The overlay system <see cref="Burst"/> fills, or null before the first burst.</summary>
    internal static ParticleSystem? OverlayParticles => overlay;

    /// <summary>The system <see cref="Particles"/> keeps for an emitter's ImGui id, or null when it has none.</summary>
    internal static ParticleSystem? ParticlesFor(uint id) => Emitters.Find(id);

    /// <summary>The opacity an emitter draws at: 1 while motion runs, falling to 0 over the reduced motion fade.</summary>
    internal static float ParticleOpacityFor(uint id) => Emitters.OpacityOf(id);

    private static void StepEmitter(ref ParticleEmitter emitter, ParticleSystem system, in ParticleSpec spec, EmitterKind kind, Rect local, bool active, bool fresh, bool reduceMotion)
    {
        var scale = Frame.Scale;
        if (!reduceMotion && fresh && active && kind != EmitterKind.Burst)
        {
            Warm(system, in spec, kind, local, scale);
        }

        if (!reduceMotion && active)
        {
            if (kind != EmitterKind.Burst)
            {
                system.Emit(in spec, kind, local, Frame.DeltaSeconds, scale);
            }
            else if (!emitter.WasActive)
            {
                system.Burst(in spec, local.Center, 0, scale);
            }
        }

        emitter.WasActive = active;
        Advance(system, ref emitter.Opacity, reduceMotion);
    }

    private static bool Advance(ParticleSystem system, ref float opacity, bool reduceMotion)
    {
        if (!reduceMotion)
        {
            opacity = 1f;
            system.Update(Frame.DeltaSeconds);
            return true;
        }

        opacity = MathF.Max(opacity - Frame.DeltaSeconds / ParticleFadeSeconds, 0f);
        if (opacity > 0f)
        {
            return true;
        }

        system.Clear();
        return false;
    }

    private static void Warm(ParticleSystem system, in ParticleSpec spec, EmitterKind kind, Rect local, float scale)
    {
        var steps = Math.Min((int)MathF.Ceiling(MathF.Max(spec.Lifetime.X, spec.Lifetime.Y) / WarmStepSeconds), MaxWarmSteps);
        for (var step = 0; step < steps; step++)
        {
            system.Emit(in spec, kind, local, WarmStepSeconds, scale);
            system.Update(WarmStepSeconds);
        }
    }

    private static void SweepEmittersOncePerFrame(int frame)
    {
        if (frame == emittersSweptFrame)
        {
            return;
        }

        emittersSweptFrame = frame;
        Emitters.Sweep(frame, WidgetStore.DefaultKeepFrames);
    }
}

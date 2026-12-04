using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Effects;

namespace Glasswork.Backend;

/// <summary>
/// Draws a <see cref="ParticleSystem"/> into a draw list as plain vertex-coloured triangles on the font atlas's white
/// pixel, with every soft edge made from vertex alpha, so particles need no texture of their own. Dots are a soft quad
/// up to four pixels and a polygon with a fading fringe past that, squares a quad with a one pixel feather that
/// flutters and shows a darker back, streaks a kite along the velocity that fades from its head to its tail, and stars
/// a fan of four arms that fade to their tips. The system goes down in one pass, in as few reservations as the 16 bit
/// indices allow, wrapped in the white pixel's texture.
/// </summary>
public static class ParticlePaint
{
    // Each reservation stays well inside the 65,536 vertices a 16 bit index reaches, so ImGui can start a new vertex
    // offset between two of them on a renderer that supports it.
    private const int ChunkParticles = 16384 / ParticleGeometry.MaxVertices;
    private const int AlphaShift = 24;

    /// <summary>
    /// Draws the live particles of <paramref name="system"/>, moved by <paramref name="offset"/> pixels, and returns how
    /// many it drew. It claims them from <see cref="ParticleBudget"/> (rolled over by <c>Frame.FrameIndex</c>) and draws
    /// only what the frame's ceiling has left. Particles whose alpha is zero cost no vertices.
    /// </summary>
    public static int Draw(ImDrawListPtr drawList, ParticleSystem system, Vector2 offset = default) => Draw(drawList, system, offset, 1f);

    /// <summary>The same, with every particle's alpha multiplied by <paramref name="opacity"/>: how a fading emitter draws.</summary>
    internal static int Draw(ImDrawListPtr drawList, ParticleSystem system, Vector2 offset, float opacity) => Draw(drawList, system, offset, opacity, Frame.FrameIndex);

    /// <summary>The same, rolling the budget over by the caller's <paramref name="frameIndex"/> rather than <see cref="Frame.FrameIndex"/>, for painters a host drives with its own frame count.</summary>
    internal static int Draw(ImDrawListPtr drawList, ParticleSystem system, Vector2 offset, float opacity, int frameIndex)
    {
        ArgumentNullException.ThrowIfNull(system);
        if (drawList.IsNull || system.Count == 0 || !(opacity > 0f))
        {
            return 0;
        }

        ParticleBudget.BeginFrame(frameIndex);
        var granted = ParticleBudget.Claim(system.Count);
        if (granted == 0)
        {
            return 0;
        }

        var whitePixel = ImGui.GetFontTexUvWhitePixel();
        drawList.PushTextureID(ImGui.GetFontTexIdWhitePixel());
        for (var start = 0; start < granted; start += ChunkParticles)
        {
            var end = Math.Min(start + ChunkParticles, granted);
            var reservedVertices = (end - start) * ParticleGeometry.MaxVertices;
            var reservedIndices = (end - start) * ParticleGeometry.MaxIndices;
            drawList.PrimReserve(reservedIndices, reservedVertices);
            var mesh = new ParticleMesh(drawList, whitePixel);
            Write(ref mesh, system, start, end, offset, opacity);
            mesh.Commit(drawList);
            drawList.PrimUnreserve(reservedIndices - mesh.IndicesWritten, reservedVertices - mesh.VerticesWritten);
        }

        drawList.PopTextureID();
        return granted;
    }

    private static void Write(ref ParticleMesh mesh, ParticleSystem system, int start, int end, Vector2 offset, float opacity)
    {
        var shapes = system.Shapes;
        var positions = system.Positions;
        var velocities = system.Velocities;
        var sizes = system.Sizes;
        var rotations = system.Rotations;
        var colors = system.Colors;
        for (var particle = start; particle < end; particle++)
        {
            var size = sizes[particle];
            var color = ParticleGeometry.Faded(colors[particle], opacity);
            if (size <= ParticleGeometry.MinimumPixels || color >> AlphaShift == 0u)
            {
                continue;
            }

            var position = positions[particle] + offset;
            switch (shapes[particle])
            {
                case ParticleShape.Square:
                    ParticleGeometry.Square(ref mesh, position, size, rotations[particle], color);
                    break;
                case ParticleShape.Streak:
                    ParticleGeometry.Streak(ref mesh, position, velocities[particle], size, color);
                    break;
                case ParticleShape.Star:
                    ParticleGeometry.Star(ref mesh, position, size, rotations[particle], color);
                    break;
                default:
                    ParticleGeometry.Dot(ref mesh, position, size, color);
                    break;
            }
        }
    }
}

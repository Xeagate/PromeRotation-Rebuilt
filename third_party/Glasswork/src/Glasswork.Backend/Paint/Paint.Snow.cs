using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend.Effects;
using Glasswork.Effects;

namespace Glasswork.Backend;

public static partial class Paint
{
    private const float MinimumFlakePixels = 0.05f;
    private const float CapShadowPixels = 2.5f;
    private const float CapShadowAlpha = 0.28f;
    private const float CapFringePixels = 1f;
    private const int CapGlints = 3;
    private const float GlintDepth = 0.3f;
    private const float GlintSize = 5f;
    private const float RimeAlpha = 0.85f;
    private const int FrostVisibleAlpha = 1;
    private const int CapPoints = Glasswork.Effects.SnowLedges.ContourPoints;

    private static readonly Color CapTop = Color.White;
    private static readonly Color CapBase = Color.FromHex(0xA9C1DE);
    private static readonly Color BokehDefault = new(0.92f, 0.95f, 1f, 0.55f);
    private static readonly Color FrostDefault = new(0.93f, 0.97f, 1f);
    private static uint[] frostColors = new uint[256];
    private static int[] frostVertices = new int[256];

    /// <summary>
    /// Draws a snow field's far and mid flakes, the layers behind content: call it before what the snow falls behind,
    /// then <see cref="Bokeh"/> after it. Each flake is a sprite of its grown crystal from the layer's
    /// <see cref="GlassLayer.WinterAtlas"/>, from the smallest atlas level at least as large as it shows, turned by its
    /// rotation and tinted by the spec's colour; without an atlas (no layer, or the crystals still growing) each is a
    /// soft dot. <paramref name="origin"/> is the field's top left in screen pixels and <paramref name="opacity"/>
    /// multiplies every flake's alpha. The whole layer is one draw command. Returns the flakes drawn. It reads nothing
    /// from <see cref="Frame"/>: the caller steps the field and decides what the accessibility switches allow.
    /// </summary>
    public static int Snow(ImDrawListPtr drawList, SnowField field, Vector2 origin, in SnowSpec spec, GlassLayer? glass, float opacity = 1f)
    {
        ArgumentNullException.ThrowIfNull(field);
        var tint = spec.Color.A > 0f ? spec.Color : Color.White;
        return Flakes(drawList, field, origin, 0, field.FirstOf(SnowDepth.Near), tint, glass, opacity, false);
    }

    /// <summary>
    /// Draws a snow field's near flakes, large soft out-of-focus discs, the layer in front of content: call it after
    /// what the snow falls behind. Each is the atlas's bokeh sprite (a disc with a brighter rim) in the spec's bokeh
    /// colour, or a soft dot without an atlas. Returns the discs drawn.
    /// </summary>
    public static int Bokeh(ImDrawListPtr drawList, SnowField field, Vector2 origin, in SnowSpec spec, GlassLayer? glass, float opacity = 1f)
    {
        ArgumentNullException.ThrowIfNull(field);
        var tint = spec.BokehColor.A > 0f ? spec.BokehColor : BokehDefault;
        return Flakes(drawList, field, origin, field.FirstOf(SnowDepth.Near), field.Capacity, tint, glass, opacity, true);
    }

    /// <summary>
    /// Draws snow ledges: each cap as a mound along its ledge's top from <see cref="SnowLedges.Contour"/>, white at its
    /// top shading to a cool blue at its base with a one pixel feather above, a soft shadow just under it, and on a
    /// cap at least a third full three glints that twinkle on <paramref name="time"/>; then the shaken-off clumps.
    /// <paramref name="inset"/> keeps each cap that many pixels in from its ledge's ends (a quarter of a rounded corner
    /// is right), <paramref name="scale"/> is the pixels per logical unit, and <paramref name="frameIndex"/> is the
    /// host's frame count, which rolls the <see cref="ParticleBudget"/> the clumps draw against.
    /// </summary>
    public static void SnowLedges(ImDrawListPtr drawList, SnowLedges ledges, float inset, double time, float scale, int frameIndex, float opacity = 1f)
    {
        ArgumentNullException.ThrowIfNull(ledges);
        if (drawList.IsNull || !(opacity > 0f))
        {
            return;
        }

        Span<Vector2> contour = stackalloc Vector2[CapPoints];
        var caps = 0;
        for (var ledge = 0; ledge < ledges.Count; ledge++)
        {
            caps += ledges.Contour(ledge, inset, contour) > 0 ? 1 : 0;
        }

        if (caps > 0)
        {
            DrawCaps(drawList, ledges, inset, time, scale, opacity, caps, contour);
        }

        ParticlePaint.Draw(drawList, ledges.Clumps, Vector2.Zero, opacity, frameIndex);
    }

    /// <summary>
    /// Draws a frost field over <paramref name="rect"/> as a grid of vertex alpha, the field's nodes stretched evenly
    /// across the rect: each node's alpha is its cover times the spec's opacity, full on a vein and the spec's haze share
    /// between them, in the spec's colour; quads with no frost at any corner are left out, so a clear middle costs
    /// nothing. No blur and no texture: one mesh on the white pixel. Returns the vertices written.
    /// </summary>
    public static int Frost(ImDrawListPtr drawList, FrostField field, Rect rect, in FrostSpec spec, float opacity = 1f)
    {
        ArgumentNullException.ThrowIfNull(field);
        if (drawList.IsNull || rect.IsEmpty || !(opacity > 0f))
        {
            return 0;
        }

        var nodes = field.Columns * field.Rows;
        if (frostColors.Length < nodes)
        {
            frostColors = new uint[nodes];
            frostVertices = new int[nodes];
        }

        var color = spec.Color.A > 0f ? spec.Color : FrostDefault;
        var strength = (spec.Opacity > 0f ? MathF.Min(spec.Opacity, 1f) : 0.6f) * MathF.Min(opacity, 1f);
        var haze = spec.Haze > 0f ? MathF.Min(spec.Haze, 1f) : 0.22f;
        var cover = field.Cover;
        var veins = field.Veins;
        for (var node = 0; node < nodes; node++)
        {
            frostColors[node] = WinterMesh.Packed(color, cover[node] * strength * (haze + (1f - haze) * veins[node]));
            frostVertices[node] = -1;
        }

        var quads = 0;
        var vertices = 0;
        for (var row = 0; row < field.Rows - 1; row++)
        {
            for (var column = 0; column < field.Columns - 1; column++)
            {
                var corner = row * field.Columns + column;
                if (!FrostQuadVisible(corner, field.Columns))
                {
                    continue;
                }

                quads++;
                vertices += Claim(corner) + Claim(corner + 1) + Claim(corner + field.Columns) + Claim(corner + field.Columns + 1);
            }
        }

        if (quads == 0)
        {
            return 0;
        }

        var mesh = new AmbientMesh(drawList, AmbientMesh.WhitePixelTexture(drawList), quads * 6, vertices);
        var step = new Vector2(rect.Width / (field.Columns - 1), rect.Height / (field.Rows - 1));
        var written = 0;
        for (var node = 0; node < nodes; node++)
        {
            if (frostVertices[node] < 0)
            {
                continue;
            }

            frostVertices[node] = written++;
            mesh.Vertex(rect.Min + new Vector2(node % field.Columns, node / field.Columns) * step, frostColors[node]);
        }

        for (var row = 0; row < field.Rows - 1; row++)
        {
            for (var column = 0; column < field.Columns - 1; column++)
            {
                var corner = row * field.Columns + column;
                if (FrostQuadVisible(corner, field.Columns))
                {
                    mesh.Quad(frostVertices[corner], frostVertices[corner + 1], frostVertices[corner + field.Columns + 1], frostVertices[corner + field.Columns]);
                }
            }
        }

        mesh.Close();
        return vertices;
    }

    /// <summary>
    /// Tiles a rime texture over a rounded rect as a sprite, for a surface without glass (a solid panel, the glass's
    /// fallback fill): <paramref name="texture"/>, or the layer's generated <see cref="GlassLayer.RimeTexture"/> when 0,
    /// at <paramref name="texelScale"/> pixels per texel from the rect's corner, white at <paramref name="amount"/>
    /// times its alpha. Nothing is drawn without a texture.
    /// </summary>
    public static void Rime(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style, float amount, GlassLayer? glass, nint texture = 0, float texelScale = 1f)
    {
        if (!CanDraw(drawList, rect) || !(amount > 0f))
        {
            return;
        }

        var source = texture != 0 ? texture : glass?.RimeTexture ?? 0;
        if (source == 0)
        {
            return;
        }

        Span<Vector2> outline = stackalloc Vector2[RoundedOutline.MaxPoints];
        var count = RoundedOutline.Build(outline, rect, radius, style);
        var tile = RimeSprite.TileSize(source, texelScale);
        if (!(tile > 0f))
        {
            return;
        }

        var color = Color.White.WithAlpha(MathF.Min(amount, 1f) * RimeAlpha).ToAbgr();
        GrainTiles.Emit(drawList, rect, radius.Clamped(rect.Size), outline[..count], WinterMesh.Texture(source), color, tile);
    }

    private static int Claim(int node)
    {
        if (frostVertices[node] >= 0)
        {
            return 0;
        }

        frostVertices[node] = 0;
        return 1;
    }

    private static bool FrostQuadVisible(int corner, int columns) =>
        (frostColors[corner] >> 24) >= FrostVisibleAlpha || (frostColors[corner + 1] >> 24) >= FrostVisibleAlpha ||
        (frostColors[corner + columns] >> 24) >= FrostVisibleAlpha || (frostColors[corner + columns + 1] >> 24) >= FrostVisibleAlpha;

    private static int Flakes(ImDrawListPtr drawList, SnowField field, Vector2 origin, int first, int end, Color tint, GlassLayer? glass, float opacity, bool bokeh)
    {
        if (drawList.IsNull || !(opacity > 0f) || end <= first)
        {
            return 0;
        }

        var alphas = field.Alphas;
        var sizes = field.Sizes;
        var strength = tint.A * MathF.Min(opacity, 1f);
        var visible = 0;
        for (var flake = first; flake < end; flake++)
        {
            visible += alphas[flake] * strength > MinVisibleAlpha && sizes[flake] > MinimumFlakePixels ? 1 : 0;
        }

        if (visible == 0)
        {
            return 0;
        }

        var atlas = glass?.WinterAtlas ?? 0;
        var sprites = atlas != 0;
        var mesh = sprites
            ? new AmbientMesh(drawList, WinterMesh.Texture(atlas), visible * WinterMesh.SpriteIndices, visible * WinterMesh.SpriteVertices)
            : new AmbientMesh(drawList, AmbientMesh.WhitePixelTexture(drawList), visible * WinterMesh.SoftDotIndices, visible * WinterMesh.SoftDotVertices);
        var positions = field.Positions;
        var rotations = field.Rotations;
        var crystals = field.Crystals;
        var bokehUv = SnowAtlas.Uv(SnowAtlas.Bokeh);
        var written = 0;
        for (var flake = first; flake < end; flake++)
        {
            var alpha = alphas[flake] * strength;
            var size = sizes[flake];
            if (!(alpha > MinVisibleAlpha) || !(size > MinimumFlakePixels))
            {
                continue;
            }

            var color = tint.WithAlpha(MathF.Min(alpha, 1f)).ToAbgr();
            var center = origin + positions[flake];
            if (!sprites)
            {
                WinterMesh.SoftDot(ref mesh, ref written, center, size * (bokeh ? 0.5f : 0.6f), color);
                continue;
            }

            var uv = bokeh ? bokehUv : SnowAtlas.Uv(SnowAtlas.Crystal(crystals[flake], SnowAtlas.LevelFor(size)));
            WinterMesh.Sprite(ref mesh, ref written, center, size, bokeh ? 0f : rotations[flake], uv, color);
        }

        mesh.Close();
        return visible;
    }

    private static void DrawCaps(ImDrawListPtr drawList, SnowLedges ledges, float inset, double time, float scale, float opacity, int caps, Span<Vector2> contour)
    {
        const int Points = CapPoints;
        const int Rows = 5;
        var vertices = caps * Points * Rows;
        var indices = caps * (Points - 1) * 3 * 6;
        var mesh = new AmbientMesh(drawList, AmbientMesh.WhitePixelTexture(drawList), indices, vertices);
        var top = CapTop.MultiplyAlpha(opacity).ToAbgr();
        var fringe = top & WinterMesh.RgbMask;
        var bottom = CapBase.MultiplyAlpha(opacity).ToAbgr();
        var shadow = Color.Black.WithAlpha(CapShadowAlpha * opacity).ToAbgr();
        var shade = shadow & WinterMesh.RgbMask;
        var unit = scale > 0f ? scale : 1f;
        var written = 0;
        for (var ledge = 0; ledge < ledges.Count; ledge++)
        {
            if (ledges.Contour(ledge, inset, contour) == 0)
            {
                continue;
            }

            var seat = ledges.Seat(ledge);
            var first = written;
            for (var point = 0; point < Points; point++)
            {
                mesh.Vertex(contour[point] - new Vector2(0f, CapFringePixels * unit), fringe);
            }

            for (var point = 0; point < Points; point++)
            {
                mesh.Vertex(contour[point], top);
            }

            for (var point = 0; point < Points; point++)
            {
                mesh.Vertex(new Vector2(contour[point].X, seat), bottom);
            }

            for (var point = 0; point < Points; point++)
            {
                mesh.Vertex(new Vector2(contour[point].X, seat), shadow);
            }

            for (var point = 0; point < Points; point++)
            {
                mesh.Vertex(new Vector2(contour[point].X, seat + CapShadowPixels * unit), shade);
            }

            written += Points * Rows;
            for (var point = 0; point < Points - 1; point++)
            {
                CapStrip(ref mesh, first, point, 0);
                CapStrip(ref mesh, first, point, 1);
                CapStrip(ref mesh, first, point, 3);
            }
        }

        mesh.Close();
        DrawGlints(drawList, ledges, inset, time, unit, opacity, contour);
    }

    private static void CapStrip(ref AmbientMesh mesh, int first, int point, int row)
    {
        const int Points = CapPoints;
        var upper = first + row * Points + point;
        var lower = upper + Points;
        mesh.Quad(upper, upper + 1, lower + 1, lower);
    }

    // Three glints per cap at seeded points along it, a third of its height down from the top, each twinkling at its own
    // rate on the clock it is given; a still clock leaves them where they are.
    private static void DrawGlints(ImDrawListPtr drawList, SnowLedges ledges, float inset, double time, float unit, float opacity, Span<Vector2> contour)
    {
        var glints = 0;
        for (var ledge = 0; ledge < ledges.Count; ledge++)
        {
            glints += ledges.Depth(ledge) >= GlintDepth ? CapGlints : 0;
        }

        if (glints == 0)
        {
            return;
        }

        var whitePixel = ImGui.GetFontTexUvWhitePixel();
        drawList.PushTextureID(AmbientMesh.WhitePixelTexture(drawList));
        drawList.PrimReserve(glints * ParticleGeometry.StarIndices, glints * ParticleGeometry.StarVertices);
        var mesh = new ParticleMesh(drawList, whitePixel);
        var clock = (float)(time % 3600.0);
        for (var ledge = 0; ledge < ledges.Count; ledge++)
        {
            var depth = ledges.Depth(ledge);
            if (depth < GlintDepth || ledges.Contour(ledge, inset, contour) == 0)
            {
                continue;
            }

            var seat = ledges.Seat(ledge);
            for (var glint = 0; glint < CapGlints; glint++)
            {
                var seed = ledge * 13.1f + glint * 9.3f;
                var along = 0.2f + Hash(seed) * 0.6f;
                var index = along * (CapPoints - 1);
                var lower = (int)index;
                var point = Vector2.Lerp(contour[lower], contour[Math.Min(lower + 1, CapPoints - 1)], index - lower);
                var twinkle = MathF.Max(0f, MathF.Sin(clock * (2f + glint) + seed));
                var alpha = 0.55f * twinkle * MathF.Min(1f, depth * 2f) * opacity;
                var at = new Vector2(point.X, point.Y + (seat - point.Y) * 0.35f);
                ParticleGeometry.Star(ref mesh, at, GlintSize * unit, 0f, Color.White.WithAlpha(alpha).ToAbgr());
            }
        }

        mesh.Commit(drawList);
        drawList.PrimUnreserve(glints * ParticleGeometry.StarIndices - mesh.IndicesWritten, glints * ParticleGeometry.StarVertices - mesh.VerticesWritten);
        drawList.PopTextureID();
    }

    private static float Hash(float value)
    {
        var wave = MathF.Sin(value * 127.1f + 311.7f) * 43758.547f;
        return wave - MathF.Floor(wave);
    }
}

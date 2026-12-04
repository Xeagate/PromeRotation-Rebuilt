using System;
using System.Numerics;

namespace Glasswork.Effects;

/// <summary>
/// Snow that piles up on the tops of rects (icons, cards, panels, a dock) and shakes off when touched: each ledge
/// holds a depth from 0 to 1 that grows by <see cref="Accumulate"/>, each at its own pace so a row of icons never
/// fills in step, and <see cref="Shake"/> throws its snow off as clumps that arc and fall (<see cref="Clumps"/>). A cap
/// is a mound along the ledge's top edge whose height is the depth times <see cref="MaxHeight"/> (never past a fifth of
/// the ledge's width), tapered to its ends and lumpy along its top; <see cref="Contour"/> gives its outline. Ledges are
/// kept by index, so the rects may move from frame to frame. Draw thread only.
/// </summary>
public sealed class SnowLedges
{
    /// <summary>The points <see cref="Contour"/> writes for a cap, left to right.</summary>
    public const int ContourPoints = 15;

    private const float WidthShare = 0.2f;
    private const float RateShareMinimum = 0.6f;
    private const float RateShareMaximum = 1.4f;
    private const float ClumpsPerDepth = 26f;
    private const float ClumpWidth = 50f;
    private const float TaperPower = 0.55f;
    private const float BumpFloor = 0.62f;
    private const float BumpRange = 0.38f;
    private const float EndLift = 0.15f;
    private const float EndShare = 0.12f;
    private const float SeatDepth = 0.8f;
    private const int ClumpCapacity = 512;

    private readonly Rect[] rects;
    private readonly float[] depths;
    private readonly float[] rateShares;
    private readonly float[] bumps;
    private readonly Color[] clumpColors = [Color.White];
    private float scale = 1f;
    private int count;

    /// <summary>Creates room for <paramref name="capacity"/> ledges, their paces and lumps seeded by <paramref name="seed"/>.</summary>
    public SnowLedges(int capacity = 32, uint seed = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        Capacity = capacity;
        rects = new Rect[capacity];
        depths = new float[capacity];
        rateShares = new float[capacity];
        bumps = new float[capacity * ContourPoints];
        var random = new ParticleRandom(seed);
        for (var ledge = 0; ledge < capacity; ledge++)
        {
            rateShares[ledge] = random.Range(RateShareMinimum, RateShareMaximum);
            for (var point = 0; point < ContourPoints; point++)
            {
                bumps[ledge * ContourPoints + point] = random.NextFloat();
            }
        }

        Clumps = new ParticleSystem(ClumpCapacity, seed ^ 0x9E3779B9u);
    }

    /// <summary>The most ledges the set holds.</summary>
    public int Capacity { get; }

    /// <summary>The ledges the last <see cref="Place"/> set.</summary>
    public int Count => count;

    /// <summary>A full cap's height in logical units, before the fifth-of-the-width limit; 8.5 by default.</summary>
    public float MaxHeight { get; set; } = 8.5f;

    /// <summary>The colour shaken-off clumps take; white by default.</summary>
    public Color ClumpColor
    {
        get => clumpColors[0];
        set => clumpColors[0] = value;
    }

    /// <summary>The clumps <see cref="Shake"/> throws off, in the same pixels as the ledges; <see cref="Update"/> moves them.</summary>
    public ParticleSystem Clumps { get; }

    /// <summary>
    /// Sets where the ledges are this frame, in pixels at <paramref name="pixelsPerUnit"/>: ledge N is the rect at
    /// index N, keeping the depth it had, and the count becomes the span's length (past <see cref="Capacity"/> is
    /// ignored). A ledge no longer placed keeps its depth until it is placed again.
    /// </summary>
    public void Place(ReadOnlySpan<Rect> placed, float pixelsPerUnit = 1f)
    {
        count = Math.Min(placed.Length, Capacity);
        scale = pixelsPerUnit > 0f ? pixelsPerUnit : 1f;
        placed[..count].CopyTo(rects);
    }

    /// <summary>Where ledge <paramref name="index"/> is, in pixels.</summary>
    public Rect RectOf(int index) => rects[Checked(index)];

    /// <summary>Ledge <paramref name="index"/>'s depth, 0 (bare) to 1 (full).</summary>
    public float Depth(int index) => depths[Checked(index)];

    /// <summary>Sets ledge <paramref name="index"/>'s depth, clamped to 0 to 1: a ledge that starts the season already snowed on.</summary>
    public void SetDepth(int index, float depth) => depths[Checked(index)] = Math.Clamp(float.IsFinite(depth) ? depth : 0f, 0f, 1f);

    /// <summary>Ledge <paramref name="index"/>'s cap height in pixels now.</summary>
    public float CapHeight(int index)
    {
        var ledge = Checked(index);
        var full = MathF.Min(MaxHeight * scale, MathF.Max(rects[ledge].Width, 0f) * WidthShare);
        return depths[ledge] * full;
    }

    /// <summary>
    /// Adds snow to every placed ledge: <paramref name="rate"/> is the depth a ledge of average pace gains per second,
    /// and each ledge gains between 0.6 and 1.4 times that, its own share from the seed. Depths stop at 1.
    /// </summary>
    public void Accumulate(float deltaSeconds, float rate)
    {
        if (!(deltaSeconds > 0f) || !(rate > 0f))
        {
            return;
        }

        for (var ledge = 0; ledge < count; ledge++)
        {
            depths[ledge] = MathF.Min(depths[ledge] + rate * rateShares[ledge] * deltaSeconds, 1f);
        }
    }

    /// <summary>Adds <paramref name="amount"/> of depth to ledge <paramref name="index"/>, as a flake landing on it would; depths stop at 1.</summary>
    public void Deposit(int index, float amount)
    {
        var ledge = Checked(index);
        depths[ledge] = Math.Clamp(depths[ledge] + amount, 0f, 1f);
    }

    /// <summary>
    /// Shakes ledge <paramref name="index"/>'s snow off: its depth drops to 0 and, when <paramref name="throwClumps"/>
    /// is set, the cap breaks into clumps (about 26 for a full cap on a 50 unit wide ledge) that pop up and fall under
    /// gravity. Returns the depth it held, 0 when there was nothing to shake.
    /// </summary>
    public float Shake(int index, bool throwClumps = true)
    {
        var ledge = Checked(index);
        var shed = depths[ledge];
        if (shed <= 0f)
        {
            return 0f;
        }

        if (throwClumps)
        {
            var rect = rects[ledge];
            var height = CapHeight(ledge);
            var widthShare = Math.Clamp(rect.Width / (ClumpWidth * scale), 0.5f, 3f);
            var clumps = (int)MathF.Round(shed * ClumpsPerDepth * widthShare);
            var cap = new Rect(new Vector2(rect.Min.X, rect.Min.Y - height), new Vector2(rect.Max.X, rect.Min.Y));
            var spec = ClumpSpec();
            Clumps.Scatter(in spec, cap, clumps, scale);
        }

        depths[ledge] = 0f;
        return shed;
    }

    /// <summary>The placed ledge whose rect, or the cap on top of it, holds <paramref name="point"/> (pixels), or -1; the last placed wins where ledges overlap.</summary>
    public int HitTest(Vector2 point)
    {
        for (var ledge = count - 1; ledge >= 0; ledge--)
        {
            var rect = rects[ledge];
            var reach = new Rect(new Vector2(rect.Min.X, rect.Min.Y - CapHeight(ledge)), rect.Max);
            if (reach.Contains(point))
            {
                return ledge;
            }
        }

        return -1;
    }

    /// <summary>Moves the shaken-off clumps on by <paramref name="deltaSeconds"/>.</summary>
    public void Update(float deltaSeconds) => Clumps.Update(deltaSeconds);

    /// <summary>
    /// Writes ledge <paramref name="index"/>'s cap outline into <paramref name="points"/>: <see cref="ContourPoints"/>
    /// points along its top from left to right, in pixels, across the ledge's width less <paramref name="inset"/>
    /// pixels at each end (a quarter of a rounded corner keeps the cap off the curve). The cap's base runs along the
    /// rect's top edge, a little below it so it seats. Returns the points written, 0 when the cap is under half a pixel
    /// tall or the span is too short.
    /// </summary>
    public int Contour(int index, float inset, Span<Vector2> points)
    {
        var ledge = Checked(index);
        var height = CapHeight(ledge);
        var rect = rects[ledge];
        var left = rect.Min.X + MathF.Max(inset, 0f);
        var width = rect.Max.X - MathF.Max(inset, 0f) - left;
        if (height < 0.5f || width < 2f || points.Length < ContourPoints)
        {
            return 0;
        }

        var seat = rect.Min.Y + SeatDepth * scale;
        for (var point = 0; point < ContourPoints; point++)
        {
            var along = point / (float)(ContourPoints - 1);
            var taper = MathF.Pow(MathF.Max(MathF.Sin(MathF.PI * along), 0f), TaperPower);
            var end = along < EndShare || along > 1f - EndShare ? EndLift : 0f;
            var bump = BumpFloor + bumps[ledge * ContourPoints + point] * BumpRange + end;
            points[point] = new Vector2(left + along * width, seat - height * taper * bump);
        }

        return ContourPoints;
    }

    /// <summary>The seat line a cap's base runs along for ledge <paramref name="index"/>, in pixels.</summary>
    public float Seat(int index) => rects[Checked(index)].Min.Y + SeatDepth * scale;

    private ParticleSpec ClumpSpec() => new()
    {
        Shape = ParticleShape.Dot,
        Lifetime = new Vector2(0.8f, 1.3f),
        Speed = new Vector2(30f, 90f),
        Spread = 0.9f,
        Gravity = new Vector2(0f, 520f),
        Drag = 0.3f,
        Size = new Vector2(1.8f, 4.2f),
        SizeEnd = 0.8f,
        FadeOut = 0.45f,
        Colors = clumpColors,
    };

    private int Checked(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Capacity);
        return index;
    }
}

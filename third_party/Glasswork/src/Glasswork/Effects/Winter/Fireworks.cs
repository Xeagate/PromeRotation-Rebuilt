using System;
using System.Numerics;

namespace Glasswork.Effects;

/// <summary>
/// A fireworks show in pixels: rockets that climb from a launch point and ease to a stop where they burst, the burst's
/// stars in a <see cref="ParticleSystem"/> (<see cref="Stars"/>), and a brief flash where each shell opens.
/// <see cref="Launch"/> fires one shell, <see cref="Burst"/> opens one where it stands, and <see cref="Show"/>
/// launches them at a steady pace across an area, cycling the shells and the colour pairs of
/// <see cref="ShowColors"/> for a midnight moment. Everything is sized in the constructor and randomness comes from the
/// seed, so nothing allocates afterwards and the same calls replay the same show. Draw thread only.
/// </summary>
public sealed class Fireworks
{
    /// <summary>The most rockets in flight at once; a launch past it bursts the oldest early.</summary>
    public const int MaxRockets = 16;

    /// <summary>The most flashes alive at once; a burst past it takes the oldest's place.</summary>
    public const int MaxFlashes = 16;

    private const float FlightFloor = 0.9f;
    private const float FlightPerPixel = 1f / 1200f;
    private const float FlashSeconds = 0.3f;
    private const float FlashSize = 90f;
    private const float ShowGapMinimum = 0.6f;
    private const float ShowGapMaximum = 1.4f;
    private const int RingStars = 48;

    private static readonly Color[] DefaultShowColors =
    [
        Color.FromHex(0xFFCE6E), Color.FromHex(0xFF8A3D),
        Color.FromHex(0xFF6E96), Color.FromHex(0xFFC8DC),
        Color.FromHex(0x78BEFF), Color.FromHex(0xDCF0FF),
        Color.FromHex(0x7CE0A0), Color.FromHex(0xE6FFF0),
    ];

    private readonly Vector2[] rocketStarts = new Vector2[MaxRockets];
    private readonly Vector2[] rocketEnds = new Vector2[MaxRockets];
    private readonly Vector2[] rocketPositions = new Vector2[MaxRockets];
    private readonly Vector2[] rocketVelocities = new Vector2[MaxRockets];
    private readonly float[] rocketAges = new float[MaxRockets];
    private readonly float[] rocketFlights = new float[MaxRockets];
    private readonly float[] rocketScales = new float[MaxRockets];
    private readonly FireworkShell[] rocketShells = new FireworkShell[MaxRockets];
    private readonly ReadOnlyMemory<Color>[] rocketColors = new ReadOnlyMemory<Color>[MaxRockets];
    private readonly Vector2[] flashPositions = new Vector2[MaxFlashes];
    private readonly float[] flashAges = new float[MaxFlashes];
    private readonly float[] flashSizes = new float[MaxFlashes];
    private readonly float[] flashAlphas = new float[MaxFlashes];
    private readonly Color[] flashColors = new Color[MaxFlashes];
    private ParticleRandom random;
    private int rocketCount;
    private int flashCount;
    private float untilNextShow;
    private int showLaunches;

    /// <summary>Creates a show whose bursts share <paramref name="capacity"/> stars, its randomness seeded by <paramref name="seed"/>.</summary>
    public Fireworks(int capacity = 2048, uint seed = 1)
    {
        Stars = new ParticleSystem(capacity, seed);
        random = new ParticleRandom(seed ^ 0x5BD1E995u);
    }

    /// <summary>The stars of every burst, in the same pixels as the launches.</summary>
    public ParticleSystem Stars { get; }

    /// <summary>The colour pairs <see cref="Show"/> takes in turn, two colours per shell: gold, rose, ice and green by default.</summary>
    public ReadOnlyMemory<Color> ShowColors { get; set; } = DefaultShowColors;

    /// <summary>Rockets in flight.</summary>
    public int RocketCount => rocketCount;

    /// <summary>Each rocket's head in pixels.</summary>
    public ReadOnlySpan<Vector2> RocketPositions => rocketPositions.AsSpan(0, rocketCount);

    /// <summary>Each rocket's velocity in pixels per second; a painter draws its trail behind it.</summary>
    public ReadOnlySpan<Vector2> RocketVelocities => rocketVelocities.AsSpan(0, rocketCount);

    /// <summary>Live flashes.</summary>
    public int FlashCount => flashCount;

    /// <summary>Where each flash is, in pixels.</summary>
    public ReadOnlySpan<Vector2> FlashPositions => flashPositions.AsSpan(0, flashCount);

    /// <summary>Each flash's diameter in pixels.</summary>
    public ReadOnlySpan<float> FlashSizes => flashSizes.AsSpan(0, flashCount);

    /// <summary>Each flash's opacity now, falling from 1 to 0 over three tenths of a second.</summary>
    public ReadOnlySpan<float> FlashAlphas => flashAlphas.AsSpan(0, flashCount);

    /// <summary>Each flash's colour, the first of its shell's.</summary>
    public ReadOnlySpan<Color> FlashColors => flashColors.AsSpan(0, flashCount);

    /// <summary>
    /// The stars of a <paramref name="shell"/> in <paramref name="colors"/> (each star picks one; a willow cools
    /// through them instead), as a spec in logical units. Build one to burst a shell from your own system.
    /// </summary>
    public static ParticleSpec ShellSpec(FireworkShell shell, ReadOnlyMemory<Color> colors) => shell switch
    {
        FireworkShell.Willow => new ParticleSpec
        {
            Shape = ParticleShape.Streak,
            BurstCount = 80,
            Lifetime = new Vector2(2.2f, 3f),
            Speed = new Vector2(90f, 135f),
            Spread = MathF.PI,
            Gravity = new Vector2(0f, 70f),
            Drag = 0.85f,
            Size = new Vector2(8f, 12f),
            SizeEnd = 0.4f,
            FadeOut = 0.6f,
            Twinkle = 0.35f,
            Colors = colors,
            ColorOverLife = true,
        },
        FireworkShell.Ring => new ParticleSpec
        {
            Shape = ParticleShape.Star,
            BurstCount = RingStars,
            Lifetime = new Vector2(1.2f, 1.5f),
            Speed = new Vector2(150f, 150f),
            Spread = MathF.PI,
            Gravity = new Vector2(0f, 25f),
            Drag = 0.6f,
            Size = new Vector2(7f, 9f),
            SizeEnd = 0.5f,
            FadeOut = 0.5f,
            Twinkle = 0.4f,
            Colors = colors,
        },
        _ => new ParticleSpec
        {
            Shape = ParticleShape.Streak,
            BurstCount = 70,
            Lifetime = new Vector2(1.1f, 1.7f),
            Speed = new Vector2(120f, 170f),
            Spread = MathF.PI,
            Gravity = new Vector2(0f, 60f),
            Drag = 0.7f,
            Size = new Vector2(5f, 7f),
            SizeEnd = 0.5f,
            FadeOut = 0.45f,
            Twinkle = 0.2f,
            Colors = colors,
        },
    };

    /// <summary>
    /// Launches a <paramref name="shell"/> from <paramref name="from"/> (pixels): the rocket climbs, slowing, and
    /// bursts at <paramref name="burstAt"/> in <paramref name="colors"/> after about a second, longer the further it
    /// flies. <paramref name="scale"/> turns the shell's logical units into pixels.
    /// </summary>
    public void Launch(FireworkShell shell, Vector2 from, Vector2 burstAt, ReadOnlyMemory<Color> colors, float scale = 1f)
    {
        if (rocketCount == MaxRockets)
        {
            Explode(0);
        }

        var rocket = rocketCount++;
        rocketStarts[rocket] = from;
        rocketEnds[rocket] = burstAt;
        rocketPositions[rocket] = from;
        rocketVelocities[rocket] = Vector2.Zero;
        rocketAges[rocket] = 0f;
        rocketFlights[rocket] = FlightFloor + Vector2.Distance(from, burstAt) * FlightPerPixel / MathF.Max(scale, 0.01f);
        rocketScales[rocket] = scale > 0f ? scale : 1f;
        rocketShells[rocket] = shell;
        rocketColors[rocket] = colors;
    }

    /// <summary>Opens a <paramref name="shell"/> at <paramref name="at"/> (pixels) in <paramref name="colors"/> now, with its flash.</summary>
    public void Burst(FireworkShell shell, Vector2 at, ReadOnlyMemory<Color> colors, float scale = 1f)
    {
        var unit = scale > 0f ? scale : 1f;
        var spec = ShellSpec(shell, colors);
        if (shell == FireworkShell.Ring)
        {
            Stars.Ring(in spec, at, spec.BurstCount, unit);
        }
        else
        {
            Stars.Burst(in spec, at, 0, unit);
        }

        AddFlash(at, FlashSize * unit, colors.IsEmpty ? Color.White : colors.Span[0]);
    }

    /// <summary>
    /// Runs the show over <paramref name="area"/> (pixels) for <paramref name="deltaSeconds"/>: about
    /// <paramref name="perSecond"/> launches a second from the area's bottom, between a fifth and four fifths across,
    /// each bursting in the upper half, the shells cycling peony, willow, ring and the colours stepping through
    /// <see cref="ShowColors"/> two at a time. It only launches; call <see cref="Update"/> to move everything.
    /// </summary>
    public void Show(Rect area, float deltaSeconds, float perSecond, float scale = 1f)
    {
        if (!(deltaSeconds > 0f) || !(perSecond > 0f))
        {
            return;
        }

        untilNextShow -= deltaSeconds;
        if (untilNextShow > 0f)
        {
            return;
        }

        untilNextShow = random.Range(ShowGapMinimum, ShowGapMaximum) / perSecond;
        var from = new Vector2(random.Range(area.Min.X + area.Width * 0.2f, area.Min.X + area.Width * 0.8f), area.Max.Y);
        var burstAt = new Vector2(random.Range(area.Min.X + area.Width * 0.15f, area.Min.X + area.Width * 0.85f), random.Range(area.Min.Y + area.Height * 0.15f, area.Min.Y + area.Height * 0.45f));
        var shell = (FireworkShell)(showLaunches % 3);
        var colors = ShowColors;
        var pairs = Math.Max(colors.Length / 2, 1);
        var pair = showLaunches % pairs;
        var shellColors = colors.Length >= 2 ? colors.Slice(pair * 2, 2) : colors;
        showLaunches++;
        Launch(shell, from, burstAt, shellColors, scale);
    }

    /// <summary>Moves the flashes, the stars and the rockets on by <paramref name="deltaSeconds"/>, bursting the rockets that arrive; a burst's stars and flash start from where it opens.</summary>
    public void Update(float deltaSeconds)
    {
        if (!(deltaSeconds > 0f))
        {
            return;
        }

        var flash = 0;
        while (flash < flashCount)
        {
            var age = flashAges[flash] + deltaSeconds;
            if (age >= FlashSeconds)
            {
                RemoveFlash(flash);
                continue;
            }

            flashAges[flash] = age;
            var left = 1f - age / FlashSeconds;
            flashAlphas[flash] = left * left;
            flash++;
        }

        Stars.Update(deltaSeconds);
        var rocket = 0;
        while (rocket < rocketCount)
        {
            var age = rocketAges[rocket] + deltaSeconds;
            var flight = rocketFlights[rocket];
            if (age >= flight)
            {
                Explode(rocket);
                continue;
            }

            rocketAges[rocket] = age;
            var progress = age / flight;
            var remaining = 1f - progress;
            var travel = rocketEnds[rocket] - rocketStarts[rocket];
            rocketPositions[rocket] = rocketStarts[rocket] + travel * (1f - remaining * remaining);
            rocketVelocities[rocket] = travel * (2f * remaining / flight);
            rocket++;
        }
    }

    /// <summary>Clears the rockets, the stars and the flashes, and restarts the show's pace.</summary>
    public void Clear()
    {
        rocketCount = 0;
        flashCount = 0;
        untilNextShow = 0f;
        Stars.Clear();
    }

    private void Explode(int rocket)
    {
        Burst(rocketShells[rocket], rocketEnds[rocket], rocketColors[rocket], rocketScales[rocket]);
        var last = --rocketCount;
        if (rocket == last)
        {
            rocketColors[last] = default;
            return;
        }

        rocketStarts[rocket] = rocketStarts[last];
        rocketEnds[rocket] = rocketEnds[last];
        rocketPositions[rocket] = rocketPositions[last];
        rocketVelocities[rocket] = rocketVelocities[last];
        rocketAges[rocket] = rocketAges[last];
        rocketFlights[rocket] = rocketFlights[last];
        rocketScales[rocket] = rocketScales[last];
        rocketShells[rocket] = rocketShells[last];
        rocketColors[rocket] = rocketColors[last];
        rocketColors[last] = default;
    }

    private void AddFlash(Vector2 at, float size, Color color)
    {
        var flash = flashCount < MaxFlashes ? flashCount++ : Oldest();
        flashPositions[flash] = at;
        flashAges[flash] = 0f;
        flashSizes[flash] = size;
        flashAlphas[flash] = 1f;
        flashColors[flash] = color;
    }

    private int Oldest()
    {
        var oldest = 0;
        for (var flash = 1; flash < flashCount; flash++)
        {
            if (flashAges[flash] > flashAges[oldest])
            {
                oldest = flash;
            }
        }

        return oldest;
    }

    private void RemoveFlash(int flash)
    {
        var last = --flashCount;
        flashPositions[flash] = flashPositions[last];
        flashAges[flash] = flashAges[last];
        flashSizes[flash] = flashSizes[last];
        flashAlphas[flash] = flashAlphas[last];
        flashColors[flash] = flashColors[last];
    }
}

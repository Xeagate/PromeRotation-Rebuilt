using System;

namespace Glasswork.Effects;

/// <summary>
/// The weather every winter effect shares: one <see cref="Wind"/>, and an <see cref="Intensity"/> a host sets from
/// whatever it follows (the game's weather where the player stands, a slider, the season) so every snow field falls
/// heavier and every gust blows harder together. The <c>Gw</c> effects advance it once per frame through
/// <see cref="Advance"/>. Draw thread only.
/// </summary>
public static class Weather
{
    // The digits of e after the point: an arbitrary fixed seed, so the shared wind replays the same gusts every session.
    private const uint WindSeed = 0x2B7E1516u;

    private static WindField wind = new(WindSeed);
    private static float intensity = 1f;
    private static int advancedFrame = int.MinValue;

    /// <summary>
    /// 0 to 1, how heavy the weather is: every snow field drawn through <c>Gw</c> falls at its amount times this, snow
    /// ledges fill at this share of their rate, and the shared wind's gusts reach this share of their strength. 1, the
    /// default, draws every amount as given; a host following the game's weather sets it low under a clear sky and to
    /// 1 in a blizzard. Values outside 0 to 1 clamp.
    /// </summary>
    public static float Intensity
    {
        get => intensity;
        set => intensity = float.IsFinite(value) ? Math.Clamp(value, 0f, 1f) : 1f;
    }

    /// <summary>
    /// The wind the <c>Gw</c> winter effects share. A host with a wind of its own (one it steers from the game, or one
    /// it already steps) sets it here, and every effect reads that one; <see cref="Advance"/> then steps it.
    /// </summary>
    public static WindField Wind
    {
        get => wind;
        set => wind = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Moves the shared wind on by <paramref name="deltaSeconds"/> at the current <see cref="Intensity"/>, once per
    /// <paramref name="frameIndex"/>: the first effect drawn in a frame advances it and the rest read the same wind.
    /// </summary>
    public static void Advance(int frameIndex, float deltaSeconds)
    {
        if (frameIndex == advancedFrame)
        {
            return;
        }

        advancedFrame = frameIndex;
        Wind.Intensity = intensity;
        Wind.Update(deltaSeconds);
    }

    internal static void Reset()
    {
        intensity = 1f;
        advancedFrame = int.MinValue;
        wind = new WindField(WindSeed);
    }
}

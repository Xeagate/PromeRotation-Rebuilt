using System;
using Glasswork.Game;

namespace Glasswork.Backend;

/// <summary>
/// "ET 14:05" in a buffer of its own, formatted again only when the Eorzean minute or the clock style changes, so a
/// clock drawn every frame allocates nothing and formats about once every three Earth seconds.
/// </summary>
internal sealed class EorzeaClockText
{
    private const string Prefix = "ET ";

    // An Eorzean minute is 60 * 875 ticks of 1/875 Eorzean second; a Unix millisecond is 18 ticks.
    private const long TicksPerEarthMillisecond = 18;
    private const long TicksPerEorzeaMinute = 52_500;

    private readonly char[] buffer = new char[Prefix.Length + EorzeaTime.MaxFormattedLength];
    private long minute = long.MinValue;
    private bool twelveHour;
    private int length;

    /// <summary>How many times the text was formatted, for tests.</summary>
    public int Formats { get; private set; }

    /// <summary>The clock text at <paramref name="unixMilliseconds"/>, valid until the next call.</summary>
    public ReadOnlySpan<char> At(long unixMilliseconds, bool twelveHourClock)
    {
        var current = MinuteOf(unixMilliseconds);
        if (current == minute && twelveHourClock == twelveHour && length > 0)
        {
            return buffer.AsSpan(0, length);
        }

        minute = current;
        twelveHour = twelveHourClock;
        Prefix.CopyTo(buffer);
        EorzeaTime.FromUnixMilliseconds(unixMilliseconds).TryFormat(buffer.AsSpan(Prefix.Length), out var written, twelveHourClock);
        length = Prefix.Length + written;
        Formats++;
        return buffer.AsSpan(0, length);
    }

    private static long MinuteOf(long unixMilliseconds)
    {
        var ticks = (Int128)unixMilliseconds * TicksPerEarthMillisecond;
        var minutes = ticks / TicksPerEorzeaMinute;
        return (long)(ticks < 0 && ticks % TicksPerEorzeaMinute != 0 ? minutes - 1 : minutes);
    }
}

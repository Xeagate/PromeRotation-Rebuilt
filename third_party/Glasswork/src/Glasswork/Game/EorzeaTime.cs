using System;

namespace Glasswork.Game;

/// <summary>
/// A time of day on the Eorzean clock, which runs 3600 / 175 times as fast as the Earth's: an Eorzean hour lasts 175
/// Earth seconds and an Eorzean day 70 Earth minutes, counted from the Unix epoch, so every client agrees on it without
/// asking the game. All arithmetic is exact integer arithmetic on Unix milliseconds and allocates nothing.
/// </summary>
/// <param name="Hour">The Eorzean hour, 0 to 23.</param>
/// <param name="Minute">The Eorzean minute, 0 to 59.</param>
public readonly record struct EorzeaTime(int Hour, int Minute)
{
    /// <summary>How many Eorzean seconds pass in one Earth second: 3600 / 175.</summary>
    public const double EorzeaSecondsPerEarthSecond = 3600d / 175d;

    /// <summary>The longest text <see cref="TryFormat"/> writes: "12:00 PM".</summary>
    public const int MaxFormattedLength = 8;

    private const int HoursPerDay = 24;
    private const int MinutesPerHour = 60;
    private const int SecondsPerMinute = 60;
    private const int SecondsPerHour = SecondsPerMinute * MinutesPerHour;
    private const int TwelveHours = 12;

    // Eorzean seconds = Unix milliseconds * 3600 / 175 / 1000 = Unix milliseconds * 18 / 875, kept exact as ticks of 1/875 s.
    private const long TicksPerEarthMillisecond = 18;
    private const long TicksPerEorzeaSecond = 875;
    private const long TicksPerEorzeaDay = TicksPerEorzeaSecond * SecondsPerHour * HoursPerDay;

    /// <summary>The Eorzean time of day at <paramref name="unixMilliseconds"/> (milliseconds since 1970-01-01 UTC), any value of a long included.</summary>
    public static EorzeaTime FromUnixMilliseconds(long unixMilliseconds)
    {
        var secondOfDay = (int)(TickOfDay(unixMilliseconds) / TicksPerEorzeaSecond);
        return new EorzeaTime(secondOfDay / SecondsPerHour, secondOfDay % SecondsPerHour / SecondsPerMinute);
    }

    /// <summary>
    /// The Earth milliseconds from <paramref name="nowUnixMilliseconds"/> until the Eorzean clock next reads
    /// <paramref name="hour"/>:<paramref name="minute"/> at the start of that minute: later today, or on the next Eorzean
    /// day when today's has begun. Zero when it reads that minute's start exactly now; rounded up, so the clock has
    /// reached it once the milliseconds have passed.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The hour is outside 0 to 23 or the minute outside 0 to 59.</exception>
    public static long MillisecondsUntil(long nowUnixMilliseconds, int hour, int minute)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(hour);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(hour, HoursPerDay);
        ArgumentOutOfRangeException.ThrowIfNegative(minute);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(minute, MinutesPerHour);
        var target = ((long)hour * SecondsPerHour + (long)minute * SecondsPerMinute) * TicksPerEorzeaSecond;
        var ahead = target - TickOfDay(nowUnixMilliseconds);
        if (ahead < 0)
        {
            ahead += TicksPerEorzeaDay;
        }

        return (ahead + TicksPerEarthMillisecond - 1) / TicksPerEarthMillisecond;
    }

    /// <summary>
    /// Writes the time into <paramref name="destination"/> with the invariant culture: "14:05" on the 24 hour clock, or
    /// "2:05 PM" on the 12 hour clock (midnight is "12:00 AM", noon "12:00 PM"). False, with nothing written, when the
    /// destination is too short; <see cref="MaxFormattedLength"/> is always enough.
    /// </summary>
    public bool TryFormat(Span<char> destination, out int written, bool twelveHour = false)
    {
        written = 0;
        var hour = Math.Clamp(Hour, 0, HoursPerDay - 1);
        var minute = Math.Clamp(Minute, 0, MinutesPerHour - 1);
        if (!twelveHour)
        {
            return TryWrite(destination, hour, true, minute, ReadOnlySpan<char>.Empty, out written);
        }

        var shown = hour % TwelveHours == 0 ? TwelveHours : hour % TwelveHours;
        return TryWrite(destination, shown, false, minute, hour < TwelveHours ? " AM" : " PM", out written);
    }

    private static long TickOfDay(long unixMilliseconds)
    {
        var ticks = (Int128)unixMilliseconds * TicksPerEarthMillisecond;
        var ofDay = (long)(ticks % TicksPerEorzeaDay);
        return ofDay < 0 ? ofDay + TicksPerEorzeaDay : ofDay;
    }

    private static bool TryWrite(Span<char> destination, int hour, bool padHour, int minute, ReadOnlySpan<char> suffix, out int written)
    {
        var hourDigits = padHour || hour >= 10 ? 2 : 1;
        var length = hourDigits + 3 + suffix.Length;
        if (destination.Length < length)
        {
            written = 0;
            return false;
        }

        var position = 0;
        if (hourDigits == 2)
        {
            destination[position++] = Digit(hour / 10);
        }

        destination[position++] = Digit(hour % 10);
        destination[position++] = ':';
        destination[position++] = Digit(minute / 10);
        destination[position++] = Digit(minute % 10);
        suffix.CopyTo(destination[position..]);
        written = length;
        return true;
    }

    private static char Digit(int value) => (char)('0' + value);
}

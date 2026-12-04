using System;

namespace Glasswork.Forms;

/// <summary>
/// The arithmetic of a time picker's columns, pure so it is tested without ImGui: an hour column that wraps around the
/// day, a minute column that moves in steps and wraps around the hour without carrying into it (as a wheel does), and
/// the 12 hour clock's hour and half of the day. Seconds are dropped.
/// </summary>
public static class TimeStepping
{
    /// <summary>Hours in a day.</summary>
    public const int HoursPerDay = 24;

    /// <summary>Minutes in an hour, and the largest minute step.</summary>
    public const int MinutesPerHour = 60;

    /// <summary>Hours in each half of the 12 hour clock.</summary>
    public const int HoursPerHalfDay = 12;

    /// <summary>A minute step held between one minute and a whole hour.</summary>
    public static int NormalizeStep(int minuteStep) => Math.Clamp(minuteStep, 1, MinutesPerHour);

    /// <summary><paramref name="time"/> on the hour and the last multiple of the step at or before its minute, without seconds.</summary>
    public static TimeOnly Snap(TimeOnly time, int minuteStep)
    {
        var step = NormalizeStep(minuteStep);
        return new TimeOnly(time.Hour, time.Minute - time.Minute % step);
    }

    /// <summary><paramref name="time"/> moved by <paramref name="hours"/>, wrapping around midnight, with its minute kept and its seconds dropped.</summary>
    public static TimeOnly StepHour(TimeOnly time, int hours) => new(Wrap(time.Hour + hours, HoursPerDay), time.Minute);

    /// <summary>
    /// <paramref name="time"/> snapped to the step and moved by <paramref name="steps"/> of it, wrapping around the hour
    /// without changing it: with a step of 15, one step from 10:45 is 10:00.
    /// </summary>
    public static TimeOnly StepMinute(TimeOnly time, int steps, int minuteStep)
    {
        var step = NormalizeStep(minuteStep);
        var count = (MinutesPerHour + step - 1) / step;
        var index = Wrap(time.Minute / step + steps, count);
        return new TimeOnly(time.Hour, index * step);
    }

    /// <summary>True from noon on.</summary>
    public static bool IsAfternoon(TimeOnly time) => time.Hour >= HoursPerHalfDay;

    /// <summary><paramref name="time"/> in the other half of the day, twelve hours on or back.</summary>
    public static TimeOnly TogglePeriod(TimeOnly time) => StepHour(time, IsAfternoon(time) ? -HoursPerHalfDay : HoursPerHalfDay);

    /// <summary><paramref name="time"/> in the morning or the afternoon, keeping its hour on the 12 hour clock.</summary>
    public static TimeOnly WithPeriod(TimeOnly time, bool afternoon) => StepHour(time, IsAfternoon(time) == afternoon ? 0 : HoursPerHalfDay);

    /// <summary>The hour a clock shows for <paramref name="hour"/> (0 to 23): itself on the 24 hour clock, 12, 1 to 11 on the 12 hour one.</summary>
    public static int DisplayHour(int hour, bool twentyFourHour)
    {
        if (twentyFourHour)
        {
            return hour;
        }

        var half = Wrap(hour, HoursPerHalfDay);
        return half == 0 ? HoursPerHalfDay : half;
    }

    private static int Wrap(int value, int count) => ((value % count) + count) % count;
}

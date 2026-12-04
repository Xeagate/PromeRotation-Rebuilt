using System;

namespace Glasswork.Forms;

/// <summary>
/// The arithmetic of a month grid, pure so it is tested without ImGui: seven columns that start on a culture's first
/// day of the week and six rows, enough for any month, with the month's first day in the first row. The date picker
/// lays its grid out with it and moves its keyboard cursor through it. A <c>default</c> minimum or maximum leaves that
/// end of the range open.
/// </summary>
public static class CalendarMonth
{
    /// <summary>Columns in the grid, one per weekday.</summary>
    public const int Columns = 7;

    /// <summary>Rows in the grid: six, so a 31 day month that starts on the last column still fits.</summary>
    public const int Rows = 6;

    /// <summary>Cells in the grid.</summary>
    public const int Cells = Columns * Rows;

    /// <summary>The first day of the month that holds <paramref name="date"/>.</summary>
    public static DateOnly MonthOf(DateOnly date) => new(date.Year, date.Month, 1);

    /// <summary>The column <paramref name="day"/> falls in when the week starts on <paramref name="firstDayOfWeek"/>.</summary>
    public static int Column(DayOfWeek day, DayOfWeek firstDayOfWeek) => Wrap((int)day - (int)firstDayOfWeek, Columns);

    /// <summary>The weekday in <paramref name="column"/> when the week starts on <paramref name="firstDayOfWeek"/>; a column past the ends wraps.</summary>
    public static DayOfWeek Weekday(int column, DayOfWeek firstDayOfWeek) => (DayOfWeek)Wrap((int)firstDayOfWeek + column, Columns);

    /// <summary>
    /// The date in the grid's first cell for the month that holds <paramref name="month"/>: its first day, or the last
    /// <paramref name="firstDayOfWeek"/> before it. The grid of the first month of the calendar starts on its first day.
    /// </summary>
    public static DateOnly FirstCell(DateOnly month, DayOfWeek firstDayOfWeek)
    {
        var first = MonthOf(month);
        var offset = Column(first.DayOfWeek, firstDayOfWeek);
        return DateOnly.FromDayNumber(Math.Max(0, first.DayNumber - offset));
    }

    /// <summary>
    /// The date in <paramref name="cell"/> (0 at the top-left, row by row) of the grid for the month that holds
    /// <paramref name="month"/>. Only the grid of December 9999 has cells past the calendar's last day; they read as
    /// that day, so a grid that draws or picks days asks <see cref="TryDateAt"/>, which says a cell holds no day.
    /// </summary>
    public static DateOnly DateAt(DateOnly month, int cell, DayOfWeek firstDayOfWeek)
    {
        var dayNumber = (long)FirstCell(month, firstDayOfWeek).DayNumber + cell;
        return DateOnly.FromDayNumber((int)Math.Clamp(dayNumber, 0L, DateOnly.MaxValue.DayNumber));
    }

    /// <summary>
    /// The date in <paramref name="cell"/> of the grid for the month that holds <paramref name="month"/>, as
    /// <see cref="DateAt"/> gives it, or false for a cell before the calendar's first day or past its last (the end of
    /// December 9999's grid), which holds no day: the date picker draws such a cell empty and never picks it.
    /// </summary>
    /// <param name="month">Any day of the month the grid shows.</param>
    /// <param name="cell">The cell, 0 at the top-left, row by row.</param>
    /// <param name="firstDayOfWeek">The weekday of the first column.</param>
    /// <param name="date">The day in the cell, or <c>default</c> when it holds none.</param>
    /// <returns>True when the cell holds a day of the calendar.</returns>
    public static bool TryDateAt(DateOnly month, int cell, DayOfWeek firstDayOfWeek, out DateOnly date)
    {
        var dayNumber = (long)FirstCell(month, firstDayOfWeek).DayNumber + cell;
        if (dayNumber < 0L || dayNumber > DateOnly.MaxValue.DayNumber)
        {
            date = default;
            return false;
        }

        date = DateOnly.FromDayNumber((int)dayNumber);
        return true;
    }

    /// <summary>The cell <paramref name="date"/> takes in its own month's grid, 0 to <see cref="Cells"/> minus one.</summary>
    public static int CellOf(DateOnly date, DayOfWeek firstDayOfWeek) => date.DayNumber - FirstCell(date, firstDayOfWeek).DayNumber;

    /// <summary>The rows the month that holds <paramref name="month"/> fills, four to six.</summary>
    public static int RowsFor(DateOnly month, DayOfWeek firstDayOfWeek)
    {
        var first = MonthOf(month);
        var cells = Column(first.DayOfWeek, firstDayOfWeek) + DateTime.DaysInMonth(first.Year, first.Month);
        return (cells + Columns - 1) / Columns;
    }

    /// <summary>True when <paramref name="date"/> lies between <paramref name="minimum"/> and <paramref name="maximum"/>, both included.</summary>
    public static bool InRange(DateOnly date, DateOnly minimum, DateOnly maximum) =>
        date >= minimum && (maximum == default || date <= maximum);

    /// <summary><paramref name="date"/> held between <paramref name="minimum"/> and <paramref name="maximum"/>.</summary>
    public static DateOnly Clamp(DateOnly date, DateOnly minimum, DateOnly maximum)
    {
        if (date < minimum)
        {
            return minimum;
        }

        return maximum != default && date > maximum ? maximum : date;
    }

    /// <summary>
    /// <paramref name="date"/> moved by <paramref name="days"/> (the arrow keys move by one and by seven) and held in
    /// the range; never past the ends of the calendar.
    /// </summary>
    public static DateOnly Move(DateOnly date, int days, DateOnly minimum, DateOnly maximum)
    {
        var dayNumber = Math.Clamp((long)date.DayNumber + days, 0L, DateOnly.MaxValue.DayNumber);
        return Clamp(DateOnly.FromDayNumber((int)dayNumber), minimum, maximum);
    }

    /// <summary>
    /// <paramref name="date"/> moved by whole <paramref name="months"/> (the page keys), on the same day where the
    /// month has it and on its last day where it does not, held in the range and inside the calendar.
    /// </summary>
    public static DateOnly MoveMonths(DateOnly date, int months, DateOnly minimum, DateOnly maximum)
    {
        var index = Math.Clamp(MonthIndex(date) + (long)months, 0L, MonthIndex(DateOnly.MaxValue));
        var year = (int)(index / 12) + 1;
        var month = (int)(index % 12) + 1;
        var day = Math.Min(date.Day, DateTime.DaysInMonth(year, month));
        return Clamp(new DateOnly(year, month, day), minimum, maximum);
    }

    /// <summary>True when the month before the one that holds <paramref name="month"/> has a day on or after <paramref name="minimum"/>.</summary>
    public static bool HasEarlierMonth(DateOnly month, DateOnly minimum)
    {
        var first = MonthOf(month);
        return first.DayNumber > 0 && first > minimum;
    }

    /// <summary>True when the month after the one that holds <paramref name="month"/> has a day on or before <paramref name="maximum"/>.</summary>
    public static bool HasLaterMonth(DateOnly month, DateOnly maximum)
    {
        var first = MonthOf(month);
        var last = new DateOnly(first.Year, first.Month, DateTime.DaysInMonth(first.Year, first.Month));
        return last < DateOnly.MaxValue && (maximum == default || last < maximum);
    }

    private static long MonthIndex(DateOnly date) => (date.Year - 1) * 12L + date.Month - 1;

    private static int Wrap(int value, int count) => ((value % count) + count) % count;
}

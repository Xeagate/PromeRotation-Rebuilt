using System;
using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Forms;

namespace Glasswork.Backend;

public static partial class Gw
{
    private const int PickerTextChars = 64;
    private const int DayDigits = 4;
    private const int IconColumns = 8;
    private const int IconVisibleRows = 6;
    private const int MaxIconNameSlots = 8;
    private const float TimeSeparatorWidthInSpaces = 1.5f;
    private const ImGuiWindowFlags KeyboardPopupFlags = ListPopupFlags | ImGuiWindowFlags.NoNavInputs;

    // FontAwesome Free Solid: calendar, clock.
    private const string CalendarGlyph = "";
    private const string ClockGlyph = "";

    private static readonly IconNameSlot[] IconNameSlots = new IconNameSlot[MaxIconNameSlots];
    private static DateOnly dateView;
    private static DateOnly dateCursor;
    private static bool pickerKeyboard;
    private static int timeColumn;
    private static string iconQuery = string.Empty;
    private static string? iconMatchedQuery;
    private static int iconMatchedLength = -1;
    private static int iconMatchCount;
    private static int[] iconMatches = [];
    private static CultureInfo? dateCultureSource;
    private static CultureInfo? dateCulture;

    private static ReadOnlySpan<char> TwentyFourHourFormat => "HH:mm";

    private static ReadOnlySpan<char> TwelveHourFormat => "h:mm tt";

    private static ReadOnlySpan<char> MonthTitleFormat => "Y";

    private static ReadOnlySpan<char> ShortDateFormat => "d";

    private static ReadOnlySpan<char> TwoDigits => "00";

    /// <summary>The culture the pickers format and lay out with; null for the thread's current culture. The Preview pins it so its goldens read the same on every machine.</summary>
    internal static CultureInfo? PickerCulture { get; set; }

    /// <summary>The date the date picker rings as today; null for the local date. The Preview pins it so its goldens never move.</summary>
    internal static Func<DateOnly>? PickerToday { get; set; }

    /// <summary>How many choices the open icon picker's search kept.</summary>
    internal static int IconMatchCount => iconMatchCount;

    /// <summary>
    /// A date field: the date in the culture's short format with a calendar glyph, and an optional label to its left
    /// outside its width (the item width when the caller set one, the available width otherwise). A click, or Enter or
    /// Space on the focused field, opens a popover with a month grid (the key that opens it picks nothing on that
    /// frame): the month and year with arrows to the months before and
    /// after, the weekdays' initials from the culture starting on its first day of the week, today ringed in the accent,
    /// the date filled in the accent, and the days outside <paramref name="minimum"/> to <paramref name="maximum"/>
    /// dimmed and inert (a <c>default</c> end is open). In the popover the arrow keys move a cursor by a day or a week,
    /// Page Up and Page Down by a month, Enter or Space picks the cursor's day and Escape closes. Returns true on the
    /// frame a different date was picked.
    /// </summary>
    public static bool DatePicker(ImU8String label, ref DateOnly date, DateOnly minimum = default, DateOnly maximum = default)
    {
        Span<char> labelStack = stackalloc char[ControlsText.StackChars];
        var labelChars = ControlsText.Visible(label.Span, labelStack, out var rented);
        PushFieldId(label);
        var culture = DateCulture(PickerCulture ?? CultureInfo.CurrentCulture);
        Span<char> shown = stackalloc char[PickerTextChars];
        var length = date.TryFormat(shown, out var written, ShortDateFormat, culture) ? written : 0;
        var item = PickerField("##gw-date"u8, labelChars, default, shown[..length], CalendarGlyph, nameof(DatePicker));
        if (PickerActivated(in item))
        {
            ImGui.OpenPopup(item.Id);
        }

        var changed = DrawDatePopup(item.Id, item.Rect, ref date, minimum, maximum, culture);
        MarkCommitted(changed);
        ImGui.PopID();
        ControlsText.Release(rented);
        return changed;
    }

    /// <summary>
    /// A time field: the time on the 24 hour clock ("14:05"), or on the 12 hour clock with the culture's designators
    /// ("2:05 PM") when <paramref name="twentyFourHour"/> is false, with a clock glyph and an optional label to its
    /// left. A click, or Enter or Space on the focused field, opens a popover with an hour and a minute column (and a column for
    /// the half of the day on the 12 hour clock), each stepped by the chevrons above and below it, held for repeats, or
    /// by the wheel; the minute moves by <paramref name="minuteStep"/> and wraps around the hour. In the popover the
    /// left and right arrows pick a column, up and down step it, and Enter or Escape closes. Returns true on every frame
    /// the time changes.
    /// </summary>
    public static bool TimePicker(ImU8String label, ref TimeOnly time, int minuteStep = 1, bool twentyFourHour = true)
    {
        Span<char> labelStack = stackalloc char[ControlsText.StackChars];
        var labelChars = ControlsText.Visible(label.Span, labelStack, out var rented);
        PushFieldId(label);
        var culture = PickerCulture ?? CultureInfo.CurrentCulture;
        Span<char> shown = stackalloc char[PickerTextChars];
        var length = FormatTime(time, twentyFourHour, culture, shown);
        var item = PickerField("##gw-time"u8, labelChars, default, shown[..length], ClockGlyph, nameof(TimePicker));
        if (PickerActivated(in item))
        {
            ImGui.OpenPopup(item.Id);
            timeColumn = 0;
            pickerKeyboard = ImGui.GetIO().NavVisible;
        }

        var changed = DrawTimePopup(item.Id, item.Rect, ref time, minuteStep, twentyFourHour, culture);
        MarkCommitted(changed);
        ImGui.PopID();
        ControlsText.Release(rented);
        return changed;
    }

    /// <summary>
    /// An icon field: the chosen <paramref name="glyph"/> and its name from <paramref name="choices"/>, with an optional
    /// label to its left. A click, or Enter or Space on the focused field, opens a popover with a search field (focused) over a
    /// grid of the choices, eight to a row and drawn only where visible, so thousands cost what one screen of them
    /// does; the search keeps the choices whose name holds every typed word. A cell shows its name as a tooltip, the
    /// chosen one is filled in the accent, and a click, or Enter or Space on a focused cell, picks it: <paramref name="glyph"/> becomes that
    /// choice's own string. <see cref="FontAwesomeIcons.Solid"/> lists the glyphs of Dalamud's icon font. Returns true
    /// on the frame a different glyph was picked.
    /// </summary>
    public static bool IconPicker(ImU8String label, ref string glyph, ReadOnlySpan<IconChoice> choices)
    {
        Span<char> labelStack = stackalloc char[ControlsText.StackChars];
        var labelChars = ControlsText.Visible(label.Span, labelStack, out var rented);
        PushFieldId(label);
        var nameIndex = IconNameIndex(ImGui.GetID("##gw-icon"u8), glyph, choices);
        var name = nameIndex >= 0 ? choices[nameIndex].Name.AsSpan() : ReadOnlySpan<char>.Empty;
        var item = PickerField("##gw-icon"u8, labelChars, glyph, name, default, nameof(IconPicker));
        if (PickerActivated(in item))
        {
            ImGui.OpenPopup(item.Id);
        }

        var changed = DrawIconPopup(item.Id, item.Rect, ref glyph, choices);
        MarkCommitted(changed);
        ImGui.PopID();
        ControlsText.Release(rented);
        return changed;
    }

    /// <summary>
    /// The culture the date picker formats with: <paramref name="culture"/> itself when its calendar has the Gregorian
    /// months the grid lays out and covers every date (Gregorian, or Thai Buddhist, which only numbers the years
    /// differently), otherwise a read-only copy on the Gregorian calendar it lists (its own month names), or the
    /// invariant culture when it lists none. A calendar such as Um Al Qura (ar-SA) or Persian (fa-IR) names other months
    /// than the grid shows and cannot format a date outside its range at all. The copy is kept for the culture, so a
    /// frame allocates nothing.
    /// </summary>
    internal static CultureInfo DateCulture(CultureInfo culture)
    {
        if (culture.DateTimeFormat.Calendar is GregorianCalendar or ThaiBuddhistCalendar)
        {
            return culture;
        }

        if (!ReferenceEquals(dateCultureSource, culture) || dateCulture is null)
        {
            dateCulture = WithGregorianCalendar(culture);
            dateCultureSource = culture;
        }

        return dateCulture;
    }

    private static CultureInfo WithGregorianCalendar(CultureInfo culture)
    {
        var calendars = culture.OptionalCalendars;
        for (var index = 0; index < calendars.Length; index++)
        {
            if (calendars[index] is GregorianCalendar gregorian)
            {
                var copy = (CultureInfo)culture.Clone();
                copy.DateTimeFormat.Calendar = gregorian;
                return CultureInfo.ReadOnly(copy);
            }
        }

        return CultureInfo.InvariantCulture;
    }

    private static Item PickerField(ReadOnlySpan<byte> id, ReadOnlySpan<char> label, ReadOnlySpan<char> leadingGlyph, ReadOnlySpan<char> text, ReadOnlySpan<char> trailingGlyph, string kind)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        var drawList = ImGui.GetWindowDrawList();
        var fieldHeight = Px(look.ControlHeight);
        var itemHeight = MathF.Max(fieldHeight, Px(look.MinHit));
        var origin = ImGui.GetCursorScreenPos();
        var available = MathF.Max(ImGui.GetContentRegionAvail().X, 1f);
        var fieldLeft = PlaceFieldLabel(drawList, look, label, origin, itemHeight, available, out var fieldWidth);
        fieldWidth = FieldWidth(fieldLeft, origin.Y, fieldWidth);
        var item = Reserve(id, new Vector2(fieldWidth, fieldHeight));
        ref var motion = ref MotionFor(item.Id);
        var rect = ControlRect(ref motion, in item, look);
        Drive(ref motion.Value, ImGuiP.IsPopupOpen(item.Id, ImGuiPopupFlags.None) ? 1f : 0f, look.FastSpring);
        var radius = ControlCorners(rect, Corners.All(Px(look.RadiusMedium)));
        Paint.Fill(drawList, rect, radius, look.CornerStyle, Dimmed(Accessible.Surface(look, look.TertiaryBackground), item.Disabled));
        var inset = Px(look.SpaceMedium);
        var gap = Px(look.SpaceSmall);
        var iconSize = IconSize(look);
        var left = rect.X + inset;
        if (!leadingGlyph.IsEmpty)
        {
            TextPaint.Icon(drawList, new Vector2(left + iconSize * 0.5f, rect.Center.Y), leadingGlyph, iconSize, Dimmed(look.Label, item.Disabled), look);
            left += iconSize + gap;
        }

        var trailingWidth = trailingGlyph.IsEmpty ? gap : iconSize;
        var trailingCenter = new Vector2(rect.Max.X - inset - trailingWidth * 0.5f, rect.Center.Y);
        if (trailingGlyph.IsEmpty)
        {
            DrawChevron(drawList, trailingCenter, trailingWidth, Dimmed(look.SecondaryLabel, item.Disabled), true);
        }
        else
        {
            TextPaint.Icon(drawList, trailingCenter, trailingGlyph, iconSize, Dimmed(look.SecondaryLabel, item.Disabled), look);
        }

        var textRight = MathF.Max(left, rect.Max.X - inset - trailingWidth - gap);
        TextPaint.DrawInBox(drawList, new Rect(new Vector2(left, rect.Y), new Vector2(textRight, rect.Max.Y)), text, TextRole.Body, Dimmed(look.Label, item.Disabled), look, scale);
        DrawFieldBorder(drawList, look, rect, radius, motion.Value.Current, item.Disabled);
        FocusRing(drawList, in item, radius, look.CornerStyle, kind);
        return item;
    }

    private static bool BeginPickerPopup(uint id, Rect field, Vector2 size, ImGuiWindowFlags flags)
    {
        if (!ImGuiP.IsPopupOpen(id, ImGuiPopupFlags.None))
        {
            return false;
        }

        var look = Frame.Look;
        var viewport = ImGui.GetMainViewport();
        var top = ContentPopupPlacement.Top(field.Y, field.Max.Y, size.Y, Px(look.SpaceExtraSmall), viewport.WorkPos.Y, viewport.WorkPos.Y + viewport.WorkSize.Y);
        var left = Math.Clamp(field.X, viewport.WorkPos.X, MathF.Max(viewport.WorkPos.X, viewport.WorkPos.X + viewport.WorkSize.X - size.X));
        ImGui.SetNextWindowPos(new Vector2(left, top));
        ImGui.SetNextWindowSize(size);
        var radius = Corners.All(Px(look.RadiusLarge));
        PushPopupStyle(look, Px(look.SpaceMedium), radius.TopLeft);
        var shown = ImGuiP.BeginPopupEx(id, flags);
        PopPopupStyle();
        if (shown)
        {
            DrawPopupCard(look, radius);
        }

        return shown;
    }

    private static bool DrawDatePopup(uint id, Rect field, ref DateOnly date, DateOnly minimum, DateOnly maximum, CultureInfo culture)
    {
        var look = Frame.Look;
        var padding = Px(look.SpaceMedium);
        var cell = Px(look.ControlHeight);
        var header = MathF.Max(Px(look.ControlHeight), Px(look.MinHit));
        var weekdays = TextPaint.LineHeight(TextRole.Caption, look, Frame.Scale) + Px(look.SpaceSmall);
        var grid = new Vector2(CalendarMonth.Columns * cell, CalendarMonth.Rows * cell);
        var size = new Vector2(grid.X + 2f * padding, 2f * padding + header + weekdays + grid.Y);
        if (!BeginPickerPopup(id, field, size, KeyboardPopupFlags))
        {
            return false;
        }

        var appearing = ImGui.IsWindowAppearing();
        if (appearing)
        {
            dateCursor = CalendarMonth.Clamp(date, minimum, maximum);
            dateView = CalendarMonth.MonthOf(dateCursor);
            pickerKeyboard = ImGui.GetIO().NavVisible;
        }

        var origin = ImGui.GetCursorScreenPos();
        var firstDay = culture.DateTimeFormat.FirstDayOfWeek;
        DrawDateHeader(look, culture, new Rect(origin, new Vector2(origin.X + grid.X, origin.Y + header)), minimum, maximum);
        DrawWeekdays(look, culture, firstDay, new Vector2(origin.X, origin.Y + header), cell);
        var gridOrigin = new Vector2(origin.X, origin.Y + header + weekdays);
        ImGui.SetCursorScreenPos(gridOrigin);
        var days = Reserve("##gw-days"u8, grid);
        var hovered = HoveredDay(days, gridOrigin, cell, firstDay, minimum, maximum);
        var picked = days.Clicked && hovered >= 0;
        var pick = CalendarMonth.DateAt(dateView, Math.Max(0, hovered), firstDay);
        var close = false;
        if (!appearing && DateKeys(minimum, maximum, out close) && CalendarMonth.InRange(dateCursor, minimum, maximum))
        {
            picked = true;
            pick = dateCursor;
        }

        DrawDays(look, culture, date, gridOrigin, cell, firstDay, hovered, minimum, maximum);
        var changed = false;
        if (picked)
        {
            changed = date != pick;
            date = pick;
            close = true;
        }

        if (close)
        {
            ImGui.CloseCurrentPopup();
        }

        ImGui.EndPopup();
        return changed;
    }

    private static void DrawDateHeader(Look look, CultureInfo culture, Rect header, DateOnly minimum, DateOnly maximum)
    {
        var scale = Frame.Scale;
        var arrow = Px(look.ControlHeight);
        Span<char> title = stackalloc char[PickerTextChars];
        var length = dateView.TryFormat(title, out var written, MonthTitleFormat, culture) ? written : 0;
        var titleBox = new Rect(new Vector2(header.X + Px(look.SpaceSmall), header.Y), new Vector2(header.Max.X - 2f * arrow, header.Max.Y));
        TextPaint.DrawInBox(ImGui.GetWindowDrawList(), titleBox, title[..length], new TextStyle(TextRole.Headline), look.Label, look, scale);
        ImGui.SetCursorScreenPos(new Vector2(header.Max.X - 2f * arrow, header.Y));
        if (MonthArrow("##gw-month-back"u8, ImGuiDir.Left, CalendarMonth.HasEarlierMonth(dateView, minimum)))
        {
            ShowMonth(-1, minimum, maximum);
        }

        ImGui.SetCursorScreenPos(new Vector2(header.Max.X - arrow, header.Y));
        if (MonthArrow("##gw-month-next"u8, ImGuiDir.Right, CalendarMonth.HasLaterMonth(dateView, maximum)))
        {
            ShowMonth(1, minimum, maximum);
        }
    }

    private static void ShowMonth(int months, DateOnly minimum, DateOnly maximum)
    {
        dateView = CalendarMonth.MoveMonths(dateView, months, default, default);
        dateCursor = CalendarMonth.MoveMonths(dateCursor, months, minimum, maximum);
    }

    private static bool MonthArrow(ReadOnlySpan<byte> id, ImGuiDir direction, bool enabled)
    {
        var look = Frame.Look;
        var size = Px(look.ControlHeight);
        var item = Reserve(id, new Vector2(size, size));
        var drawList = ImGui.GetWindowDrawList();
        ref var motion = ref MotionFor(item.Id);
        var hover = HoverAmount(ref motion, item.Hovered && enabled);
        Paint.Circle(drawList, item.Rect.Center, size * 0.5f, look.SecondaryFill.MultiplyAlpha(hover));
        DrawPickerChevron(drawList, item.Rect.Center, Px(look.SpaceSmall), enabled ? look.Accent : look.TertiaryLabel, direction);
        FocusRing(drawList, in item, Corners.All(size * 0.5f), CornerStyle.Circular, nameof(DatePicker));
        return enabled && item.Clicked;
    }

    private static void DrawWeekdays(Look look, CultureInfo culture, DayOfWeek firstDay, Vector2 origin, float cell)
    {
        var drawList = ImGui.GetWindowDrawList();
        var height = TextPaint.LineHeight(TextRole.Caption, look, Frame.Scale);
        for (var column = 0; column < CalendarMonth.Columns; column++)
        {
            var name = culture.DateTimeFormat.GetShortestDayName(CalendarMonth.Weekday(column, firstDay));
            var initial = name.Length > 1 && char.IsHighSurrogate(name[0]) ? name.AsSpan(0, 2) : name.AsSpan(0, Math.Min(1, name.Length));
            var box = Rect.FromSize(new Vector2(origin.X + column * cell, origin.Y), new Vector2(cell, height));
            TextPaint.DrawInBox(drawList, box, initial, new TextStyle(TextRole.Caption, FontWeight.Semibold), look.SecondaryLabel, look, Frame.Scale, TextAlign.Center, TextTruncation.None);
        }
    }

    private static int HoveredDay(in Item days, Vector2 origin, float cell, DayOfWeek firstDay, DateOnly minimum, DateOnly maximum)
    {
        if (!days.Hovered)
        {
            return -1;
        }

        var local = ImGui.GetMousePos() - origin;
        var column = (int)MathF.Floor(local.X / cell);
        var row = (int)MathF.Floor(local.Y / cell);
        if (column < 0 || column >= CalendarMonth.Columns || row < 0 || row >= CalendarMonth.Rows)
        {
            return -1;
        }

        var index = row * CalendarMonth.Columns + column;
        return ShowsDay(index, firstDay, out var day) && CalendarMonth.InRange(day, minimum, maximum) ? index : -1;
    }

    private static bool ShowsDay(int cell, DayOfWeek firstDay, out DateOnly day) =>
        CalendarMonth.TryDateAt(dateView, cell, firstDay, out day) && day.Month == dateView.Month && day.Year == dateView.Year;

    private static bool DateKeys(DateOnly minimum, DateOnly maximum, out bool close)
    {
        close = ImGui.IsKeyPressed(ImGuiKey.Escape, false);
        var days = 0;
        days -= ImGui.IsKeyPressed(ImGuiKey.LeftArrow, true) ? 1 : 0;
        days += ImGui.IsKeyPressed(ImGuiKey.RightArrow, true) ? 1 : 0;
        days -= ImGui.IsKeyPressed(ImGuiKey.UpArrow, true) ? CalendarMonth.Columns : 0;
        days += ImGui.IsKeyPressed(ImGuiKey.DownArrow, true) ? CalendarMonth.Columns : 0;
        var months = 0;
        months -= ImGui.IsKeyPressed(ImGuiKey.PageUp, true) ? 1 : 0;
        months += ImGui.IsKeyPressed(ImGuiKey.PageDown, true) ? 1 : 0;
        if (days != 0 || months != 0)
        {
            dateCursor = CalendarMonth.MoveMonths(CalendarMonth.Move(dateCursor, days, minimum, maximum), months, minimum, maximum);
            dateView = CalendarMonth.MonthOf(dateCursor);
            pickerKeyboard = true;
        }

        return ImGui.IsKeyPressed(ImGuiKey.Enter, false) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter, false) || ImGui.IsKeyPressed(ImGuiKey.Space, false);
    }

    private static void DrawDays(Look look, CultureInfo culture, DateOnly selected, Vector2 origin, float cell, DayOfWeek firstDay, int hovered, DateOnly minimum, DateOnly maximum)
    {
        var drawList = ImGui.GetWindowDrawList();
        var scale = Frame.Scale;
        var today = PickerToday?.Invoke() ?? DateOnly.FromDateTime(DateTime.Now);
        var radius = (cell - Px(look.SpaceExtraSmall)) * 0.5f;
        Span<char> digits = stackalloc char[DayDigits];
        for (var index = 0; index < CalendarMonth.Cells; index++)
        {
            if (!ShowsDay(index, firstDay, out var day))
            {
                continue;
            }

            var box = Rect.FromSize(origin + new Vector2(index % CalendarMonth.Columns * cell, index / CalendarMonth.Columns * cell), new Vector2(cell, cell));
            var center = box.Center;
            var inRange = CalendarMonth.InRange(day, minimum, maximum);
            var isSelected = day == selected;
            var isToday = day == today;
            var ink = !inRange ? look.TertiaryLabel : isToday ? look.Accent : look.Label;
            if (isSelected)
            {
                Paint.Circle(drawList, center, radius, Dimmed(look.Accent, !inRange));
                ink = look.OnAccent;
            }
            else if (index == hovered)
            {
                Paint.Circle(drawList, center, radius, look.SecondaryFill);
            }

            if (isToday && !isSelected)
            {
                Paint.CircleStroke(drawList, center, radius, look.Accent, Px(FieldFocusBorderThickness));
            }

            if (pickerKeyboard && day == dateCursor)
            {
                var ring = Px(FocusRingInset);
                Paint.CircleStroke(drawList, center, radius + ring, look.FocusRing, Px(look.FocusRingThickness));
            }

            var length = day.Day.TryFormat(digits, out var written, default, CultureInfo.InvariantCulture) ? written : 0;
            var style = isSelected || isToday ? new TextStyle(TextRole.Subheadline, FontWeight.Semibold) : new TextStyle(TextRole.Subheadline);
            TextPaint.DrawInBox(drawList, box, digits[..length], style, ink, look, scale, TextAlign.Center, TextTruncation.None);
        }
    }

    private static bool DrawTimePopup(uint id, Rect field, ref TimeOnly time, int minuteStep, bool twentyFourHour, CultureInfo culture)
    {
        var look = Frame.Look;
        var padding = Px(look.SpaceMedium);
        var column = Px(look.ControlHeightLarge);
        var separator = Px(look.SpaceSmall) * TimeSeparatorWidthInSpaces;
        var columns = twentyFourHour ? 2 : 3;
        var height = 2f * Px(look.ControlHeightSmall) + Px(look.ControlHeightLarge);
        var width = columns * column + (columns - 1) * separator;
        if (!BeginPickerPopup(id, field, new Vector2(width + 2f * padding, height + 2f * padding), KeyboardPopupFlags))
        {
            return false;
        }

        var origin = ImGui.GetCursorScreenPos();
        var keyed = false;
        var close = !ImGui.IsWindowAppearing() && TimeKeys(columns, minuteStep, ref time, out keyed);
        var changed = keyed;
        for (var index = 0; index < columns; index++)
        {
            var left = origin.X + index * (column + separator);
            ImGui.SetCursorScreenPos(new Vector2(left, origin.Y));
            changed |= TimeColumn(index, new Vector2(column, height), ref time, minuteStep, twentyFourHour, culture);
            if (index == 0)
            {
                var colon = Rect.FromSize(new Vector2(left + column, origin.Y), new Vector2(separator, height));
                TextPaint.DrawInBox(ImGui.GetWindowDrawList(), colon, ":", new TextStyle(TextRole.Title2), look.SecondaryLabel, look, Frame.Scale, TextAlign.Center, TextTruncation.None);
            }
        }

        if (close)
        {
            ImGui.CloseCurrentPopup();
        }

        ImGui.EndPopup();
        return changed;
    }

    private static bool TimeColumn(int index, Vector2 size, ref TimeOnly time, int minuteStep, bool twentyFourHour, CultureInfo culture)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        ImGui.PushID((nint)(index + 1));
        var item = Reserve("##gw-time-column"u8, size);
        ImGui.PopID();
        var io = ImGui.GetIO();
        var step = Px(look.ControlHeightSmall);
        var up = new Rect(item.Rect.Min, new Vector2(item.Rect.Max.X, item.Rect.Y + step));
        var down = new Rect(new Vector2(item.Rect.X, item.Rect.Max.Y - step), item.Rect.Max);
        var pointer = io.MousePos;
        var direction = 0;
        if (MouseHeld(in item) && item.Hovered)
        {
            var pulses = ControlsMath.RepeatCount(io.MouseDownDurationPrev[0], io.MouseDownDuration[0], io.KeyRepeatDelay, io.KeyRepeatRate);
            direction = up.Contains(pointer) ? pulses : down.Contains(pointer) ? -pulses : 0;
        }

        if (item.Hovered && io.MouseWheel != 0f)
        {
            direction += io.MouseWheel > 0f ? 1 : -1;
        }

        if (item.Clicked || direction != 0)
        {
            timeColumn = index;
        }

        var next = StepTime(time, index, direction, minuteStep);
        var changed = next != time;
        time = next;
        var drawList = ImGui.GetWindowDrawList();
        var value = new Rect(new Vector2(item.Rect.X, up.Max.Y), new Vector2(item.Rect.Max.X, down.Y));
        var radius = Corners.All(Px(look.RadiusMedium));
        Paint.Fill(drawList, value, radius, look.CornerStyle, Accessible.SecondaryFill(look));
        if (pickerKeyboard && timeColumn == index)
        {
            Paint.Stroke(drawList, value.Inflate(Px(FocusRingInset)), Corners.All(radius.TopLeft + Px(FocusRingInset)), look.CornerStyle, look.FocusRing, Px(look.FocusRingThickness));
        }

        var chevron = Px(look.SpaceSmall);
        DrawPickerChevron(drawList, up.Center, chevron, item.Hovered && up.Contains(pointer) ? look.Label : look.SecondaryLabel, ImGuiDir.Up);
        DrawPickerChevron(drawList, down.Center, chevron, item.Hovered && down.Contains(pointer) ? look.Label : look.SecondaryLabel, ImGuiDir.Down);
        Span<char> text = stackalloc char[PickerTextChars];
        var length = TimeColumnText(time, index, twentyFourHour, culture, text);
        TextPaint.DrawInBox(drawList, value, text[..length], new TextStyle(index < 2 ? TextRole.Title2 : TextRole.Headline), look.Label, look, scale, TextAlign.Center, TextTruncation.None);
        Inspected(nameof(TimePicker), item.Id);
        return changed;
    }

    private static bool TimeKeys(int columns, int minuteStep, ref TimeOnly time, out bool changed)
    {
        changed = false;
        if (ImGui.IsKeyPressed(ImGuiKey.LeftArrow, true))
        {
            timeColumn = Math.Max(0, timeColumn - 1);
            pickerKeyboard = true;
        }

        if (ImGui.IsKeyPressed(ImGuiKey.RightArrow, true))
        {
            timeColumn = Math.Min(columns - 1, timeColumn + 1);
            pickerKeyboard = true;
        }

        timeColumn = Math.Clamp(timeColumn, 0, columns - 1);
        var direction = (ImGui.IsKeyPressed(ImGuiKey.UpArrow, true) ? 1 : 0) - (ImGui.IsKeyPressed(ImGuiKey.DownArrow, true) ? 1 : 0);
        if (direction != 0)
        {
            pickerKeyboard = true;
            var next = StepTime(time, timeColumn, direction, minuteStep);
            changed = next != time;
            time = next;
        }

        return ImGui.IsKeyPressed(ImGuiKey.Escape, false) || ImGui.IsKeyPressed(ImGuiKey.Enter, false) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter, false);
    }

    private static TimeOnly StepTime(TimeOnly time, int column, int steps, int minuteStep)
    {
        if (steps == 0)
        {
            return time;
        }

        return column switch
        {
            0 => TimeStepping.StepHour(time, steps),
            1 => TimeStepping.StepMinute(time, steps, minuteStep),
            _ => steps % 2 != 0 ? TimeStepping.TogglePeriod(time) : time,
        };
    }

    private static int TimeColumnText(TimeOnly time, int column, bool twentyFourHour, CultureInfo culture, Span<char> destination)
    {
        int written;
        switch (column)
        {
            case 0:
                var hour = TimeStepping.DisplayHour(time.Hour, twentyFourHour);
                return hour.TryFormat(destination, out written, twentyFourHour ? TwoDigits : default, CultureInfo.InvariantCulture) ? written : 0;
            case 1:
                return time.Minute.TryFormat(destination, out written, TwoDigits, CultureInfo.InvariantCulture) ? written : 0;
            default:
                var designator = TimeStepping.IsAfternoon(time) ? culture.DateTimeFormat.PMDesignator : culture.DateTimeFormat.AMDesignator;
                var shown = designator.Length > 0 ? designator.AsSpan() : TimeStepping.IsAfternoon(time) ? "PM" : "AM";
                var length = Math.Min(shown.Length, destination.Length);
                shown[..length].CopyTo(destination);
                return length;
        }
    }

    private static int FormatTime(TimeOnly time, bool twentyFourHour, CultureInfo culture, Span<char> destination)
    {
        var format = twentyFourHour ? TwentyFourHourFormat : TwelveHourFormat;
        var provider = twentyFourHour ? CultureInfo.InvariantCulture : culture;
        return time.TryFormat(destination, out var written, format, provider) ? written : 0;
    }

    private static bool DrawIconPopup(uint id, Rect field, ref string glyph, ReadOnlySpan<IconChoice> choices)
    {
        var look = Frame.Look;
        var padding = Px(look.SpaceMedium);
        var cell = Px(look.MinHit);
        var filter = MathF.Max(Px(look.ControlHeight), Px(look.MinHit)) + ImGui.GetStyle().ItemSpacing.Y;
        var grid = new Vector2(IconColumns * cell, IconVisibleRows * cell);
        if (!BeginPickerPopup(id, field, new Vector2(grid.X + 2f * padding, 2f * padding + filter + grid.Y), ListPopupFlags))
        {
            return false;
        }

        var appearing = ImGui.IsWindowAppearing();
        if (appearing)
        {
            iconQuery = string.Empty;
            ImGui.SetKeyboardFocusHere();
        }

        TextField(ref iconQuery, GwStrings.SearchIconsUtf8);
        RefreshIconMatches(choices, appearing);
        PushListStyle(look);
        var open = ImGui.BeginChild("##gw-icons"u8, grid, false, ImGuiWindowFlags.NavFlattened);
        PopListStyle();
        var changed = false;
        if (open)
        {
            changed = DrawIconGrid(look, cell, ref glyph, choices);
        }

        ImGui.EndChild();
        if (changed || ImGui.IsKeyPressed(ImGuiKey.Escape, false))
        {
            ImGui.CloseCurrentPopup();
        }

        ImGui.EndPopup();
        return changed;
    }

    private static void RefreshIconMatches(ReadOnlySpan<IconChoice> choices, bool force)
    {
        if (!force && ReferenceEquals(iconMatchedQuery, iconQuery) && iconMatchedLength == choices.Length)
        {
            return;
        }

        if (iconMatches.Length < choices.Length)
        {
            Array.Resize(ref iconMatches, choices.Length);
        }

        iconMatchedQuery = iconQuery;
        iconMatchedLength = choices.Length;
        iconMatchCount = 0;
        var query = iconQuery.AsSpan();
        for (var index = 0; index < choices.Length; index++)
        {
            if (IconFilter.Matches(choices[index].Name, query))
            {
                iconMatches[iconMatchCount] = index;
                iconMatchCount++;
            }
        }
    }

    private static bool DrawIconGrid(Look look, float cell, ref string glyph, ReadOnlySpan<IconChoice> choices)
    {
        if (iconMatchCount == 0)
        {
            DrawNoMatches(look, cell, default);
            return false;
        }

        var changed = false;
        var rows = (iconMatchCount + IconColumns - 1) / IconColumns;
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, Vector2.Zero);
        var clipper = new ImGuiListClipper();
        clipper.Begin(rows, cell);
        while (clipper.Step())
        {
            for (var row = clipper.DisplayStart; row < clipper.DisplayEnd; row++)
            {
                for (var column = 0; column < IconColumns; column++)
                {
                    var match = row * IconColumns + column;
                    if (match >= iconMatchCount)
                    {
                        break;
                    }

                    if (column > 0)
                    {
                        ImGui.SameLine(0f, 0f);
                    }

                    var index = iconMatches[match];
                    if (DrawIconCell(look, cell, in choices[index], index, string.Equals(choices[index].Glyph, glyph, StringComparison.Ordinal)))
                    {
                        changed = !string.Equals(glyph, choices[index].Glyph, StringComparison.Ordinal);
                        glyph = choices[index].Glyph;
                    }
                }
            }
        }

        ImGui.PopStyleVar();
        return changed;
    }

    private static bool DrawIconCell(Look look, float cell, in IconChoice choice, int index, bool chosen)
    {
        ImGui.PushID((nint)(index + 1));
        var item = Reserve("##gw-glyph"u8, new Vector2(cell, cell));
        ImGui.PopID();
        ref var motion = ref MotionFor(item.Id);
        var hover = HoverAmount(ref motion, item.Hovered);
        var drawList = ImGui.GetWindowDrawList();
        var tile = item.Rect.Inset(Px(look.SpaceExtraSmall) * 0.5f);
        var radius = Corners.All(Px(look.RadiusSmall));
        if (chosen)
        {
            Paint.Fill(drawList, tile, radius, look.CornerStyle, look.Accent);
        }
        else
        {
            Paint.Fill(drawList, tile, radius, look.CornerStyle, look.SecondaryFill.MultiplyAlpha(hover));
        }

        TextPaint.Icon(drawList, tile.Center, choice.Glyph, IconSize(look), chosen ? look.OnAccent : look.Label, look);
        FocusRing(drawList, in item, radius, look.CornerStyle, nameof(IconPicker));
        if (item.Hovered)
        {
            Tooltip(choice.Name);
        }

        return PickerActivated(in item);
    }

    // ImGui's keyboard navigation activates an item on Space alone in the ImGui Dalamud ships, so Enter on a focused
    // field or cell is read here, as the pickers promise it.
    private static bool PickerActivated(in Item item) =>
        !item.Disabled && (Activated(in item) ||
                           (item.KeyboardFocused && (ImGui.IsKeyPressed(ImGuiKey.Enter, false) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter, false))));

    private static int IconNameIndex(uint id, string glyph, ReadOnlySpan<IconChoice> choices)
    {
        var slot = 0;
        for (var index = 0; index < MaxIconNameSlots; index++)
        {
            if (IconNameSlots[index].Id == id)
            {
                slot = index;
                break;
            }

            if (IconNameSlots[index].LastFrame < IconNameSlots[slot].LastFrame)
            {
                slot = index;
            }
        }

        ref var entry = ref IconNameSlots[slot];
        entry.LastFrame = Frame.FrameIndex;
        if (entry.Id == id && ReferenceEquals(entry.Glyph, glyph) && entry.Length == choices.Length)
        {
            return entry.Index;
        }

        entry.Id = id;
        entry.Glyph = glyph;
        entry.Length = choices.Length;
        entry.Index = -1;
        for (var index = 0; index < choices.Length; index++)
        {
            if (string.Equals(choices[index].Glyph, glyph, StringComparison.Ordinal))
            {
                entry.Index = index;
                break;
            }
        }

        return entry.Index;
    }

    private static void DrawPickerChevron(ImDrawListPtr drawList, Vector2 center, float width, Color color, ImGuiDir direction)
    {
        var half = width * 0.5f;
        var quarter = width * 0.25f;
        var along = direction switch
        {
            ImGuiDir.Up => new Vector2(0f, -1f),
            ImGuiDir.Down => new Vector2(0f, 1f),
            ImGuiDir.Left => new Vector2(-1f, 0f),
            _ => new Vector2(1f, 0f),
        };
        var across = new Vector2(-along.Y, along.X);
        drawList.PathLineTo(center - along * quarter + across * half);
        drawList.PathLineTo(center + along * quarter);
        drawList.PathLineTo(center - along * quarter - across * half);
        drawList.PathStroke(color.ToAbgr(), ImDrawFlags.None, Px(ChevronThickness));
    }

    private struct IconNameSlot
    {
        public uint Id;
        public string? Glyph;
        public int Length;
        public int Index;
        public int LastFrame;
    }
}

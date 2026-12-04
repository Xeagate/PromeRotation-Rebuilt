using System;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

internal readonly record struct TableHeaderLayout(float LabelX, float LabelWidth, float ArrowCenterX);

internal static class TableLayout
{
    public const int MaxColumns = 64;

    public static ImGuiTableFlags ImGuiFlags(GwTableFlags flags)
    {
        var mapped = ImGuiTableFlags.PadOuterX;
        mapped |= Map(flags, GwTableFlags.Sortable, ImGuiTableFlags.Sortable);
        mapped |= Map(flags, GwTableFlags.Resizable, ImGuiTableFlags.Resizable);
        mapped |= Map(flags, GwTableFlags.Reorderable, ImGuiTableFlags.Reorderable);
        mapped |= Map(flags, GwTableFlags.Hideable, ImGuiTableFlags.Hideable);
        mapped |= Map(flags, GwTableFlags.ScrollY, ImGuiTableFlags.ScrollY);
        return mapped;
    }

    public static ImGuiTableColumnFlags ColumnFlags(bool stretch, bool defaultSort)
    {
        var mapped = stretch ? ImGuiTableColumnFlags.WidthStretch : ImGuiTableColumnFlags.WidthFixed;
        return defaultSort ? mapped | ImGuiTableColumnFlags.DefaultSort : mapped;
    }

    public static float ColumnWidthOrWeight(float width, bool stretch, float scale)
    {
        if (width <= 0f)
        {
            return 0f;
        }

        return stretch ? width : width * scale;
    }

    public static ulong WithNumeric(ulong mask, int column, bool numeric)
    {
        if ((uint)column >= MaxColumns)
        {
            return mask;
        }

        var bit = 1UL << column;
        return numeric ? mask | bit : mask & ~bit;
    }

    public static bool IsNumeric(ulong mask, int column) => (uint)column < MaxColumns && (mask & (1UL << column)) != 0;

    public static TextAlign Align(bool numeric) => numeric ? TextAlign.End : TextAlign.Start;

    public static float CenterOffset(float rowHeight, float contentHeight)
    {
        if (contentHeight <= 0f)
        {
            return 0f;
        }

        return MathF.Max(0f, (rowHeight - contentHeight) * 0.5f);
    }

    public static TableHeaderLayout Header(float left, float right, float labelWidth, float arrowWidth, float gap, bool numeric, bool sorted)
    {
        var available = MathF.Max(0f, right - left);
        var arrowSlot = sorted ? arrowWidth + gap : 0f;
        var shown = Math.Clamp(labelWidth, 0f, MathF.Max(0f, available - arrowSlot));
        if (numeric)
        {
            var labelX = left + available - shown;
            return new TableHeaderLayout(labelX, shown, labelX - gap - arrowWidth * 0.5f);
        }

        return new TableHeaderLayout(left, shown, left + shown + gap + arrowWidth * 0.5f);
    }

    public static bool ReadSort(ref bool dirty, int count, int columnIndex, ImGuiSortDirection direction, out int column, out bool descending)
    {
        column = count > 0 ? columnIndex : -1;
        descending = count > 0 && direction == ImGuiSortDirection.Descending;
        if (!dirty)
        {
            return false;
        }

        dirty = false;
        return true;
    }

    private static ImGuiTableFlags Map(GwTableFlags flags, GwTableFlags flag, ImGuiTableFlags mapped) =>
        (flags & flag) != 0 ? mapped : ImGuiTableFlags.None;
}

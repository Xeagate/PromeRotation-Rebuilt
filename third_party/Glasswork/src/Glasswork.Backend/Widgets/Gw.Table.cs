using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

public static partial class Gw
{
    private const int TableStyleColors = 10;
    private const int TableStyleVars = 2;
    private const int TableItemStyleColors = 4;
    private const float TableZebraAlpha = 0.5f;
    private const float TableSelectionAlpha = 0.18f;
    private const float TableSelectionBarWidth = 2f;
    private const int TableColumnKeyBase = 0x47570000;

    private static readonly TableStack Tables = new();

    /// <summary>
    /// Opens a table of <paramref name="columns"/> columns (at most 64) the way <c>ImGui.BeginTable</c> does, keeping
    /// ImGui's resizing, reordering, hiding, sorting and frozen header as <paramref name="flags"/> ask, and pushing the
    /// Look for its duration: cell padding from the medium spacing, no ImGui borders (the Look draws its own separators),
    /// the scrollbar in the Look's fills. A <paramref name="size"/> in logical units fixes the outer size; with
    /// <see cref="GwTableFlags.ScrollY"/> a positive height gives a scrolling body under a frozen header row, and zero
    /// fills the height left. When the Look's panel material is glass, the material sits behind the table's rect.
    /// Returns false when the table is not drawn, when nothing after it but <see cref="EndTable"/> may be skipped:
    /// call <see cref="EndTable"/> only when this returned true.
    /// </summary>
    public static bool BeginTable(ImU8String id, int columns, GwTableFlags flags = GwTableFlags.None, Vector2 size = default)
    {
        if (Tables.IsFull)
        {
            id.Recycle();
            return false;
        }

        SweepOncePerFrame();
        var look = Frame.Look;
        var columnCount = Math.Clamp(columns, 1, TableLayout.MaxColumns);
        var memoryKey = ImGui.GetID(id.Span);
        var pixelSize = new Vector2(Px(size.X), Px(size.Y));
        PushTableStyle(look);
        DrawTablePanel(look, flags, memoryKey, pixelSize);
        if (!ImGui.BeginTable(id, columnCount, TableLayout.ImGuiFlags(flags), pixelSize))
        {
            PopTableStyle();
            return false;
        }

        ref var table = ref Tables.Push();
        table.Flags = flags;
        table.MemoryKey = memoryKey;
        table.ColumnCount = columnCount;
        table.RowHeight = Px(look.RowHeight);
        table.RowIndex = -1;
        table.MeasuredColumn = -1;
        var window = ImGuiP.GetCurrentWindow();
        var keys = Tables.CurrentColumnKeys;
        for (var column = 0; column < columnCount; column++)
        {
            keys[column] = ImGuiP.GetID(window, TableColumnKeyBase + column);
        }

        return true;
    }

    /// <summary>
    /// Declares the next column: its <paramref name="label"/> (text after "##" is part of the id and never drawn), a
    /// <paramref name="width"/> that is a stretch weight when <paramref name="stretch"/> is set (zero shares equally) and
    /// a fixed width in logical units otherwise (zero fits the content), whether the table starts sorted by it, and
    /// whether it holds numbers, which right-aligns the column's text and its header. Call once per column after
    /// <see cref="BeginTable"/>, before <see cref="TableHeaders"/>.
    /// </summary>
    public static void TableColumn(ImU8String label, float width = 0f, bool stretch = true, bool defaultSort = false, bool numeric = false)
    {
        if (Tables.IsEmpty)
        {
            label.Recycle();
            return;
        }

        ref var table = ref Tables.Current;
        table.NumericMask = TableLayout.WithNumeric(table.NumericMask, table.DeclaredColumns, numeric);
        table.DeclaredColumns++;
        ImGui.TableSetupColumn(label, TableLayout.ColumnFlags(stretch, defaultSort), TableLayout.ColumnWidthOrWeight(width, stretch, Frame.Scale));
    }

    /// <summary>
    /// The header row, drawn by the Look: each label in footnote semibold secondary ink that brightens on hover,
    /// aligned like its column, with a small chevron beside the sorted column's label that turns between up (ascending)
    /// and down (descending) on the Look's fast spring, and a separator under the row. The clicks stay ImGui's, so
    /// sorting, reordering by drag and the context menu work as in ImGui. The row is as tall as the Look's minimum hit
    /// size and stays frozen above a scrolling body. Call after every <see cref="TableColumn"/>.
    /// </summary>
    public static void TableHeaders()
    {
        if (Tables.IsEmpty)
        {
            return;
        }

        ref var table = ref Tables.Current;
        var look = Frame.Look;
        if (table.Has(GwTableFlags.ScrollY))
        {
            ImGui.TableSetupScrollFreeze(0, 1);
        }

        var headerHeight = Px(look.MinHit);
        ImGui.PushStyleColor(ImGuiCol.TableHeaderBg, 0u);
        ImGui.TableNextRow(ImGuiTableRowFlags.Headers, headerHeight);
        ImGui.PopStyleColor();
        var native = ImGuiP.GetCurrentTable();
        if (native.HostSkipItems)
        {
            return;
        }

        var rowTop = native.RowPosY1;
        var lastVisible = -1;
        PushTableItemStyle(true);
        for (var column = 0; column < table.ColumnCount; column++)
        {
            if (!ImGui.TableSetColumnIndex(column))
            {
                continue;
            }

            DrawTableHeader(look, native, column, rowTop, headerHeight, TableLayout.IsNumeric(table.NumericMask, column));
            lastVisible = column;
        }

        ImGui.PopStyleColor(TableItemStyleColors + 1);
        OpenTableMenuPastLastColumn(table.ColumnCount, rowTop, headerHeight);
        if (lastVisible < 0 || table.Has(GwTableFlags.Borderless))
        {
            return;
        }

        ImGuiP.TablePushBackgroundChannel();
        DrawTableRule(look, native, rowTop + headerHeight, 0f);
        ImGuiP.TablePopBackgroundChannel();
    }

    /// <summary>
    /// True on the frame the sort changed, with the sorted <paramref name="column"/> and its direction: when the user
    /// clicked a header, and on the first frame, sorted by the column declared with <c>defaultSort</c> (or the first
    /// column, ascending, when none was). Sort the rows then; the flag clears once read. False for tables without
    /// <see cref="GwTableFlags.Sortable"/>. Call after <see cref="TableHeaders"/>.
    /// </summary>
    public static unsafe bool TableSortChanged(out int column, out bool descending)
    {
        column = -1;
        descending = false;
        if (Tables.IsEmpty)
        {
            return false;
        }

        var specs = ImGui.TableGetSortSpecs();
        if (specs.IsNull)
        {
            return false;
        }

        var count = specs.Handle->SpecsCount;
        var first = count > 0 ? specs.Handle->Specs : null;
        var columnIndex = first != null ? first->ColumnIndex : -1;
        var direction = first != null ? first->SortDirection : ImGuiSortDirection.None;
        var dirty = specs.Handle->SpecsDirty != 0;
        var changed = TableLayout.ReadSort(ref dirty, count, columnIndex, direction, out column, out descending);
        specs.Handle->SpecsDirty = dirty ? (byte)1 : (byte)0;
        return changed;
    }

    /// <summary>
    /// Starts row <paramref name="rowIndex"/> at the Look's row height and pushes the index as an ImGui id for its
    /// cells. Behind the row it draws a separator from the row above, a quiet fill on odd rows with
    /// <see cref="GwTableFlags.Zebra"/>, the hover wash and, when <paramref name="selected"/>, the accent at a low alpha
    /// with a two-pixel accent bar at the leading edge. In a <see cref="GwTableFlags.Selectable"/> table the whole row is
    /// one ImGui selectable that lets controls in its cells take their own clicks, and this returns true on the frame
    /// the row was clicked or activated from the keyboard. Follow it with <see cref="TableCell"/> for every cell.
    /// </summary>
    public static bool TableRow(int rowIndex, bool selected = false)
    {
        if (Tables.IsEmpty)
        {
            return false;
        }

        ref var table = ref Tables.Current;
        EndTableRow(ref table);
        ImGui.TableNextRow(ImGuiTableRowFlags.None, table.RowHeight);
        ImGui.PushID((nint)rowIndex);
        table.RowIdPushed = true;
        table.InRow = true;
        table.NextCell = 0;
        table.RowIndex = rowIndex;
        var native = ImGuiP.GetCurrentTable();
        table.RowTop = native.RowPosY1;
        if (native.HostSkipItems || !TableFirstVisibleColumn(table.ColumnCount))
        {
            return false;
        }

        table.CellVisible = true;
        var look = Frame.Look;
        var cellStart = ImGui.GetCursorScreenPos();
        var row = new Rect(new Vector2(native.WorkRect.Min.X, table.RowTop), new Vector2(native.WorkRect.Max.X, table.RowTop + table.RowHeight));
        var item = table.Has(GwTableFlags.Selectable) ? SelectableTableRow(row, selected) : HoveredTableRow(native, row);
        ImGui.SetCursorScreenPos(cellStart);
        ref var motion = ref MotionFor(item.Id);
        var hover = HoverAmount(ref motion, item.Hovered && !item.Disabled);
        Drive(ref motion.Press, item.Held && !item.Disabled ? 1f : 0f, look.FastSpring);
        PaintTableRow(look, native, in table, in item, hover, motion.Press.Current, selected);
        return item.Clicked && !item.Disabled;
    }

    /// <summary>
    /// Moves to the next cell of the row and places the cursor so the cell's content sits vertically centred in the
    /// row, using the height the column's content took the frame before. Draw the cell with <see cref="TableText"/>,
    /// <see cref="Text"/>, <see cref="Badge"/>, a control, or anything ImGui draws.
    /// </summary>
    public static void TableCell()
    {
        if (Tables.IsEmpty)
        {
            return;
        }

        ref var table = ref Tables.Current;
        if (!table.InRow)
        {
            return;
        }

        FinishTableCell(ref table);
        var column = table.NextCell;
        if (column >= table.ColumnCount)
        {
            return;
        }

        table.NextCell++;
        table.CellVisible = ImGui.TableSetColumnIndex(column);
        var remembered = ContentHeightMemory.Recall(in MotionFor(Tables.CurrentColumnKeys[column]));
        table.CellTop = table.RowTop + TableLayout.CenterOffset(table.RowHeight, remembered);
        ImGui.SetCursorScreenPos(new Vector2(ImGui.GetCursorScreenPos().X, table.CellTop));
        ImGuiP.GetCurrentWindow().DC.CursorMaxPos.Y = table.CellTop;
        table.MeasuredColumn = column;
    }

    /// <summary>
    /// A cell's text in a type role, in the Look's label ink unless a colour is given, vertically centred in the row,
    /// shortened with an ellipsis when wider than the cell and right-aligned in a numeric column. The item it reserves
    /// is as wide as the whole text, so a column that fits its content measures it.
    /// </summary>
    public static void TableText(ReadOnlySpan<char> text, TextRole role = TextRole.Body, Color? color = null)
    {
        if (Tables.IsEmpty || !Tables.Current.InRow)
        {
            return;
        }

        ref var table = ref Tables.Current;
        var look = Frame.Look;
        var scale = Frame.Scale;
        var numeric = TableLayout.IsNumeric(table.NumericMask, ImGui.TableGetColumnIndex());
        var left = ImGui.GetCursorScreenPos().X;
        var right = left + MathF.Max(0f, ImGui.GetContentRegionAvail().X);
        var width = text.IsEmpty ? 0f : TextPaint.Measure(text, role, look, scale).X;
        var disabled = IsDisabled();
        table.CellTop = table.RowTop;
        ImGui.SetCursorScreenPos(new Vector2(left, table.RowTop));
        ImGui.Dummy(new Vector2(width, table.RowHeight));
        if (!table.CellVisible || text.IsEmpty)
        {
            return;
        }

        var box = new Rect(new Vector2(left, table.RowTop), new Vector2(MathF.Max(left, right), table.RowTop + table.RowHeight));
        TextPaint.DrawInBox(ImGui.GetWindowDrawList(), box, text, role, Dimmed(color ?? look.Label, disabled), look, scale, TableLayout.Align(numeric));
    }

    /// <summary>Closes the table opened by <see cref="BeginTable"/>, ending its last row, and pops what it pushed. Call it only when <see cref="BeginTable"/> returned true.</summary>
    public static void EndTable()
    {
        if (Tables.IsEmpty)
        {
            return;
        }

        ref var table = ref Tables.Current;
        EndTableRow(ref table);
        RollTableColumnMemory(in table);
        var memoryKey = table.MemoryKey;
        ImGui.PopStyleVar();
        ImGui.EndTable();
        ImGui.PopStyleVar(TableStyleVars - 1);
        ImGui.PopStyleColor(TableStyleColors);
        ContentHeightMemory.Remember(ref MotionFor(memoryKey), ImGui.GetItemRectSize().Y);
        Tables.Pop();
    }

    private static void PushTableStyle(Look look)
    {
        ImGui.PushStyleColor(ImGuiCol.TableHeaderBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.TableBorderStrong, 0u);
        ImGui.PushStyleColor(ImGuiCol.TableBorderLight, 0u);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrab, Accessible.Fill(look).ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabHovered, look.SecondaryLabel.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabActive, look.Label.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.SeparatorHovered, Accessible.Separator(look).ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.SeparatorActive, look.Accent.ToAbgr());
        ImGui.PushStyleVar(ImGuiStyleVar.CellPadding, new Vector2(Px(look.SpaceMedium), 0f));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(Px(look.SpaceSmall), 0f));
    }

    private static void PopTableStyle()
    {
        ImGui.PopStyleVar(TableStyleVars);
        ImGui.PopStyleColor(TableStyleColors);
    }

    private static void PushTableItemStyle(bool hideText)
    {
        ImGui.PushStyleColor(ImGuiCol.Header, 0u);
        ImGui.PushStyleColor(ImGuiCol.HeaderHovered, 0u);
        ImGui.PushStyleColor(ImGuiCol.HeaderActive, 0u);
        ImGui.PushStyleColor(ImGuiCol.NavHighlight, 0u);
        if (hideText)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, 0u);
        }
    }

    private static void DrawTablePanel(Look look, GwTableFlags flags, uint memoryKey, Vector2 pixelSize)
    {
        if ((flags & GwTableFlags.Borderless) != 0 || !look.PanelMaterial.IsGlass)
        {
            return;
        }

        var available = ImGui.GetContentRegionAvail();
        var scrolls = (flags & GwTableFlags.ScrollY) != 0;
        var size = ImGuiP.CalcItemSize(pixelSize, MathF.Max(available.X, 1f), scrolls ? MathF.Max(available.Y, 1f) : 0f);
        if (size.Y <= 0f)
        {
            size.Y = ContentHeightMemory.Recall(in MotionFor(memoryKey));
        }

        if (size.X <= 0f || size.Y <= 0f)
        {
            return;
        }

        var rect = Rect.FromSize(ImGui.GetCursorScreenPos(), size);
        Paint.Material(ImGui.GetWindowDrawList(), rect, Corners.All(Px(look.RadiusLarge)), look.CornerStyle, in look.PanelMaterial, look, Frame.Glass, Frame.Scale);
    }

    private static void DrawTableHeader(Look look, ImGuiTablePtr native, int column, float rowTop, float headerHeight, bool numeric)
    {
        var scale = Frame.Scale;
        var cellLeft = ImGui.GetCursorScreenPos().X;
        var cellRight = cellLeft + MathF.Max(0f, ImGui.GetContentRegionAvail().X);
        var name = ImGuiP.TableGetColumnNameU8(native, column);
        ImGui.PushID((nint)column);
        ImGui.TableHeader(name);
        ImGui.PopID();
        var id = ImGuiP.GetItemID();
        var rect = new Rect(ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        var disabled = IsDisabled();
        var keyboardFocused = ImGui.IsItemFocused() && ImGui.GetIO().NavVisible;
        var item = new Item(rect, rect, id, ImGui.IsItemHovered(), ImGui.IsItemActive(), false, keyboardFocused, disabled);
        var sorted = (ImGui.TableGetColumnFlags(column) & ImGuiTableColumnFlags.IsSorted) != 0;
        var descending = sorted && TableColumnDescending(column);
        ref var motion = ref MotionFor(id, out var created);
        if (created)
        {
            motion.Value.Snap(descending ? 1f : 0f);
        }

        Drive(ref motion.Value, descending ? 1f : 0f, look.FastSpring);
        var hover = HoverAmount(ref motion, item.Hovered && !disabled);
        var ink = Dimmed(Color.Lerp(look.SecondaryLabel, look.Label, hover), disabled);
        var style = new TextStyle(TextRole.Footnote, FontWeight.Semibold);
        Span<char> stack = stackalloc char[ControlsText.StackChars];
        var label = ControlsText.Visible(name, stack, out var rented);
        var labelWidth = label.IsEmpty ? 0f : TextPaint.Measure(label, style, look, scale).X;
        var arrowWidth = Px(look.SpaceSmall);
        var layout = TableLayout.Header(cellLeft, cellRight, labelWidth, arrowWidth, Px(look.SpaceExtraSmall), numeric, sorted);
        var drawList = ImGui.GetWindowDrawList();
        var box = new Rect(new Vector2(layout.LabelX, rowTop), new Vector2(layout.LabelX + layout.LabelWidth, rowTop + headerHeight));
        TextPaint.DrawInBox(drawList, box, label, style, ink, look, scale);
        if (sorted)
        {
            DrawTreeChevron(drawList,new Vector2(layout.ArrowCenterX, rowTop + headerHeight * 0.5f), arrowWidth, TreeChevron.SortAngle(motion.Value.Current), ink);
        }

        FocusRing(drawList, in item, Corners.All(Px(look.RadiusSmall)), look.CornerStyle);
        ControlsText.Release(rented);
    }

    private static void OpenTableMenuPastLastColumn(int columnCount, float rowTop, float headerHeight)
    {
        if (!ImGui.IsMouseReleased(ImGuiMouseButton.Right) || ImGuiP.TableGetHoveredColumn() != columnCount)
        {
            return;
        }

        var pointer = ImGui.GetMousePos();
        if (pointer.Y >= rowTop && pointer.Y < rowTop + headerHeight)
        {
            ImGuiP.TableOpenContextMenu(-1);
        }
    }

    private static unsafe bool TableColumnDescending(int column)
    {
        var specs = ImGui.TableGetSortSpecs();
        if (specs.IsNull)
        {
            return false;
        }

        var count = specs.Handle->SpecsCount;
        var first = specs.Handle->Specs;
        for (var index = 0; index < count; index++)
        {
            var entry = first + index;
            if (entry->ColumnIndex == column)
            {
                return entry->SortDirection == ImGuiSortDirection.Descending;
            }
        }

        return false;
    }

    private static bool TableFirstVisibleColumn(int columnCount)
    {
        for (var column = 0; column < columnCount; column++)
        {
            if (ImGui.TableSetColumnIndex(column))
            {
                return true;
            }
        }

        return false;
    }

    private static Item SelectableTableRow(Rect row, bool selected)
    {
        var disabled = IsDisabled();
        PushTableItemStyle(false);
        var clicked = ImGui.Selectable("##gw.row"u8, selected, ImGuiSelectableFlags.SpanAllColumns | ImGuiSelectableFlags.AllowItemOverlap, new Vector2(0f, row.Height));
        ImGui.PopStyleColor(TableItemStyleColors);
        var keyboardFocused = ImGui.IsItemFocused() && ImGui.GetIO().NavVisible;
        return new Item(row, row, ImGuiP.GetItemID(), ImGui.IsItemHovered(), ImGui.IsItemActive(), clicked, keyboardFocused, disabled);
    }

    private static Item HoveredTableRow(ImGuiTablePtr native, Rect row)
    {
        var clip = native.Bg2ClipRectForDrawCmd;
        var min = Vector2.Max(row.Min, clip.Min);
        var max = Vector2.Min(row.Max, clip.Max);
        var hovered = max.X > min.X && max.Y > min.Y && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(min, max, false);
        return new Item(row, row, ImGui.GetID("##gw.row"u8), hovered, false, false, false, IsDisabled());
    }

    private static void PaintTableRow(Look look, ImGuiTablePtr native, in TableFrame table, in Item item, float hover, float press, bool selected)
    {
        ImGuiP.TablePushBackgroundChannel();
        var drawList = ImGui.GetWindowDrawList();
        var row = item.Rect;
        var disabled = item.Disabled;
        if (table.Has(GwTableFlags.Zebra) && (table.RowIndex & 1) == 1)
        {
            Paint.Fill(drawList, row, default, look.CornerStyle, Dimmed(Accessible.SecondaryFill(look).MultiplyAlpha(TableZebraAlpha), disabled));
        }

        var inset = Px(look.SpaceExtraSmall);
        var wash = new Rect(new Vector2(row.X + inset, row.Y), new Vector2(row.Max.X - inset, row.Max.Y));
        var radius = Corners.All(Px(look.RadiusSmall));
        Paint.Fill(drawList, wash, radius, look.CornerStyle, look.SecondaryFill.MultiplyAlpha(hover));
        Paint.Fill(drawList, wash, radius, look.CornerStyle, look.Fill.MultiplyAlpha(press));
        if (selected)
        {
            DrawTableSelection(drawList, look, wash, radius, disabled);
        }

        if (table.RowIndex > 0 && !table.Has(GwTableFlags.Borderless))
        {
            DrawTableRule(look, native, row.Y, Px(look.SpaceMedium));
        }

        FocusRing(drawList, in item, radius, look.CornerStyle);
        ImGuiP.TablePopBackgroundChannel();
    }

    private static void DrawTableSelection(ImDrawListPtr drawList, Look look, Rect wash, Corners radius, bool disabled)
    {
        Paint.Fill(drawList, wash, radius, look.CornerStyle, Dimmed(look.Accent.MultiplyAlpha(TableSelectionAlpha), disabled));
        var barWidth = Px(TableSelectionBarWidth);
        var barInset = Px(look.SpaceSmall);
        var bar = new Rect(new Vector2(wash.X, wash.Y + barInset), new Vector2(wash.X + barWidth, MathF.Max(wash.Y + barInset, wash.Max.Y - barInset)));
        Paint.Fill(drawList, bar, Corners.All(barWidth * 0.5f), CornerStyle.Circular, Dimmed(look.Accent, disabled));
    }

    private static void DrawTableRule(Look look, ImGuiTablePtr native, float y, float inset)
    {
        var thickness = Hairline();
        var left = native.WorkRect.Min.X + inset;
        var right = native.WorkRect.Max.X - inset;
        if (right <= left)
        {
            return;
        }

        var lineY = ControlsLayout.CrispLine(y, thickness);
        Paint.Hairline(ImGui.GetWindowDrawList(), new Vector2(left, lineY), new Vector2(right, lineY), Dimmed(Accessible.Separator(look), IsDisabled()), thickness);
    }

    private static void FinishTableCell(ref TableFrame table)
    {
        if (table.MeasuredColumn < 0)
        {
            return;
        }

        var height = ImGuiP.GetCurrentWindowRead().DC.CursorMaxPos.Y - table.CellTop;
        if (height > 0f)
        {
            ref var memory = ref MotionFor(Tables.CurrentColumnKeys[table.MeasuredColumn]);
            memory.Press.Snap(MathF.Max(memory.Press.Current, height));
        }

        table.MeasuredColumn = -1;
    }

    /// <summary>
    /// Ends the open row of the innermost Gw table, measuring its last cell and popping its id. ImGui's clipper ends
    /// the table's row itself when it moves the cursor between ranges, so <see cref="GwTableClipper"/> calls this
    /// before every step, while the cursor still sits in that cell.
    /// </summary>
    internal static void EndCurrentTableRow()
    {
        if (Tables.IsEmpty)
        {
            return;
        }

        EndTableRow(ref Tables.Current);
    }

    private static void EndTableRow(ref TableFrame table)
    {
        if (!table.InRow)
        {
            return;
        }

        FinishTableCell(ref table);
        if (table.RowIdPushed)
        {
            ImGui.PopID();
            table.RowIdPushed = false;
        }

        table.InRow = false;
    }

    private static void RollTableColumnMemory(in TableFrame table)
    {
        var keys = Tables.CurrentColumnKeys;
        for (var column = 0; column < table.ColumnCount; column++)
        {
            ref var memory = ref MotionFor(keys[column]);
            if (memory.Press.Current <= 0f)
            {
                continue;
            }

            ContentHeightMemory.Remember(ref memory, memory.Press.Current);
            memory.Press.Snap(0f);
        }
    }
}

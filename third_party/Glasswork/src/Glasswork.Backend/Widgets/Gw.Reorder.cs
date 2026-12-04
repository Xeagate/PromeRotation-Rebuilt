using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend.Surfaces;
using Glasswork.Components;
using Glasswork.Surfaces;

namespace Glasswork.Backend;

public static partial class Gw
{
    // Font Awesome's grip-lines, the drag handle of a reorderable row.
    private const string ReorderGripGlyph = "";

    private const int InitialReorderRows = 16;

    private static Item[] reorderRows = new Item[InitialReorderRows];
    private static uint reorderList;
    private static int reorderItem = -1;
    private static int reorderFrom;
    private static float reorderPressY;
    private static bool reorderLifted;
    private static int reorderFrame;

    /// <summary>
    /// A card of rows the user puts in order: one row per entry of <paramref name="order"/>, each <c>RowHeight</c>
    /// tall with a grip at its leading edge, the entry's <paramref name="labels"/> text and, when given,
    /// <paramref name="icon"/> in a tile, keyed by the entry so its state and its keyboard focus follow it. Pressing a
    /// grip lifts its row at once, pressing a row lifts it once the pointer has moved past the drag slop: the lifted row
    /// follows the pointer over the others on the panel material with the Look's shadow, growing by its
    /// <c>HoverLift</c> on the fast spring, the rows it passes spring aside, and releasing drops it into
    /// <paramref name="order"/>. Alt and the up or down arrow move the focused row one place. Each row is an ImGui item,
    /// so a click focuses it and the keyboard reaches it. The card takes the caller's item width or the available width.
    /// Returns true on the frame the order changed. Every entry of <paramref name="order"/> indexes
    /// <paramref name="labels"/>.
    /// </summary>
    public static bool ReorderList(ImU8String id, Span<int> order, ReadOnlySpan<string> labels, ReadOnlySpan<char> icon = default)
    {
        ValidateOrder(order, labels.Length);
        var look = Frame.Look;
        PushFieldId(id);
        var count = order.Length;
        if (reorderRows.Length < count)
        {
            Array.Resize(ref reorderRows, Math.Max(count, reorderRows.Length * 2));
        }

        var listId = ImGui.GetID("##gw-reorder"u8);
        var pitch = Px(look.RowHeight);
        var origin = ImGui.GetCursorScreenPos();
        var width = ItemWidth(MathF.Max(ImGui.GetContentRegionAvail().X, 1f));
        var rows = reorderRows.AsSpan(0, count);
        var keyboardFrom = ReserveReorderRows(order, rows, new Vector2(width, pitch), out var keyboardTarget);
        var changed = TrackReorderDrag(listId, order, rows, pitch, out var dropFrom, out var dropTarget);
        if (changed)
        {
            MoveReorderRow(order, rows, dropFrom, dropTarget, pitch);
        }
        else if (keyboardFrom >= 0 && !reorderLifted)
        {
            MoveReorderRow(order, rows, keyboardFrom, keyboardTarget, pitch);
            changed = true;
        }

        DrawReorderList(look, listId, order, labels, icon, rows, Rect.FromSize(origin, new Vector2(width, pitch * count)), pitch);
        if (reorderList == listId)
        {
            reorderFrame = Frame.FrameIndex;
        }

        MarkCommitted(changed);
        ImGui.PopID();
        return changed;
    }

    private static void ValidateOrder(ReadOnlySpan<int> order, int labelCount)
    {
        for (var position = 0; position < order.Length; position++)
        {
            if ((uint)order[position] >= (uint)labelCount)
            {
                throw new ArgumentOutOfRangeException(nameof(order), order[position], "Every entry of the order must index the labels.");
            }
        }
    }

    private static int ReserveReorderRows(ReadOnlySpan<int> order, Span<Item> rows, Vector2 size, out int keyboardTarget)
    {
        keyboardTarget = -1;
        var keyboardFrom = -1;
        var inputOutput = ImGui.GetIO();
        var stacked = rows.Length > 1;
        if (stacked)
        {
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(ImGui.GetStyle().ItemSpacing.X, 0f));
        }

        for (var position = 0; position < rows.Length; position++)
        {
            if (stacked && position == rows.Length - 1)
            {
                ImGui.PopStyleVar();
            }

            ImGui.PushID((nint)order[position]);
            rows[position] = Reserve("##gw-reorder-row"u8, size);
            Inspected(nameof(ReorderList), rows[position].Id);
            if (ImGui.IsItemFocused() && inputOutput.KeyAlt && !rows[position].Disabled)
            {
                var step = ImGui.IsKeyPressed(ImGuiKey.UpArrow, true) ? -1 : ImGui.IsKeyPressed(ImGuiKey.DownArrow, true) ? 1 : 0;
                if (step != 0)
                {
                    SurfaceNavigation.CancelNavigationMove();
                    if (position + step >= 0 && position + step < rows.Length)
                    {
                        keyboardFrom = position;
                        keyboardTarget = position + step;
                    }
                }
            }

            ImGui.PopID();
        }

        return keyboardFrom;
    }

    private static bool TrackReorderDrag(uint listId, ReadOnlySpan<int> order, ReadOnlySpan<Item> rows, float pitch, out int dropFrom, out int dropTarget)
    {
        dropFrom = -1;
        dropTarget = -1;
        if (reorderList == listId && reorderFrame < Frame.FrameIndex - 1)
        {
            // The list went undrawn mid-drag (its window closed, a tab switched): the drag ended unseen, so it drops nothing.
            ForgetReorderDrag();
        }

        var pointer = ImGui.GetMousePos();
        for (var position = 0; position < rows.Length; position++)
        {
            ref readonly var row = ref rows[position];
            if (row.Disabled)
            {
                continue;
            }

            if (row.Held && (reorderList != listId || reorderItem != order[position]))
            {
                reorderList = listId;
                reorderItem = order[position];
                reorderFrom = position;
                reorderPressY = pointer.Y;
                reorderLifted = pointer.X < row.Rect.X + Px(Frame.Look.SpaceLarge) + ReorderGripWidth(Frame.Look);
                return false;
            }

            if (reorderList != listId || reorderItem != order[position])
            {
                continue;
            }

            reorderFrom = position;
            if (row.Held)
            {
                reorderLifted |= MathF.Abs(pointer.Y - reorderPressY) > Px(Surface.DragSlop);
                return false;
            }

            var lifted = reorderLifted;
            ForgetReorderDrag();
            if (!lifted)
            {
                return false;
            }

            dropFrom = position;
            dropTarget = ReorderMath.DropIndex(position, pointer.Y - reorderPressY, pitch, rows.Length);
            return dropTarget != position;
        }

        if (reorderList == listId)
        {
            ForgetReorderDrag();
        }

        return false;
    }

    private static void ForgetReorderDrag()
    {
        reorderList = 0;
        reorderItem = -1;
        reorderLifted = false;
    }

    // Moves the entry, and every row that changed place with it: its item (keyed by the entry) goes to the new place's
    // rect, and its spring takes the difference, so it glides from where it was drawn.
    private static void MoveReorderRow(Span<int> order, Span<Item> rows, int from, int target, float pitch)
    {
        ReorderMath.Move(order, from, target);
        var step = from < target ? 1 : -1;
        var moved = rows[from];
        for (var position = from; position != target; position += step)
        {
            rows[position] = Placed(in rows[position + step], -step * pitch);
        }

        rows[target] = Placed(in moved, (target - from) * pitch);
        for (var position = Math.Min(from, target); position <= Math.Max(from, target); position++)
        {
            var oldPosition = position == target ? from : position + step;
            ref var motion = ref MotionFor(rows[position].Id);
            motion.Value.Snap(motion.Value.Current + (oldPosition - position) * pitch);
        }
    }

    private static Item Placed(in Item item, float shift)
    {
        var offset = new Vector2(0f, shift);
        return new Item(item.Rect.Translate(offset), item.HitRect.Translate(offset), item.Id, item.Hovered, item.Held, item.Clicked, item.KeyboardFocused, item.Disabled);
    }

    private static void DrawReorderList(Look look, uint listId, ReadOnlySpan<int> order, ReadOnlySpan<string> labels, ReadOnlySpan<char> icon, ReadOnlySpan<Item> rows, Rect card, float pitch)
    {
        var drawList = ImGui.GetWindowDrawList();
        var radius = Corners.All(Px(look.RadiusLarge));
        if (!card.IsEmpty)
        {
            Paint.Shadow(drawList, card, radius, look.CornerStyle, look.ShadowColor, Px(look.SpaceMedium), new Vector2(0f, Px(look.SpaceExtraSmall) * 0.5f));
            Paint.Material(drawList, card, radius, look.CornerStyle, look.PanelMaterial, look, Frame.Glass, Frame.Scale);
            Paint.Stroke(drawList, card, radius, look.CornerStyle, look.PanelBorder, Px(look.PanelBorderWidth));
        }

        var dragging = reorderList == listId && reorderLifted;
        var pointerY = ImGui.GetMousePos().Y;
        var target = dragging ? ReorderMath.DropIndex(reorderFrom, pointerY - reorderPressY, pitch, rows.Length) : -1;
        var lifted = -1;
        for (var position = 0; position < rows.Length; position++)
        {
            var isLifted = dragging && order[position] == reorderItem;
            var offset = isLifted
                ? Math.Clamp(pointerY - reorderPressY, -position * pitch, (rows.Length - 1 - position) * pitch)
                : dragging ? ReorderMath.Shift(position, reorderFrom, target) * pitch : 0f;
            ref var motion = ref MotionFor(rows[position].Id);
            if (isLifted)
            {
                motion.Value.Snap(offset);
                lifted = position;
            }
            else
            {
                Drive(ref motion.Value, offset, look.Spring);
            }

            Drive(ref motion.Press, isLifted ? 1f : 0f, look.FastSpring);
            HoverAmount(ref motion, rows[position].Hovered && !rows[position].Disabled);
            if (!isLifted)
            {
                DrawReorderRow(drawList, look, in rows[position], in motion, labels[order[position]], icon, position > 0);
            }
        }

        if (lifted >= 0)
        {
            ref var motion = ref MotionFor(rows[lifted].Id);
            DrawReorderRow(drawList, look, in rows[lifted], in motion, labels[order[lifted]], icon, false);
        }
    }

    private static void DrawReorderRow(ImDrawListPtr drawList, Look look, in Item row, in WidgetMotion motion, ReadOnlySpan<char> label, ReadOnlySpan<char> icon, bool separator)
    {
        var lift = motion.Press.Current;
        var rect = row.Rect.Translate(new Vector2(0f, motion.Value.Current));
        if (lift > 0f)
        {
            rect = rect.Scaled(1f + look.HoverLift * lift);
            var radius = Corners.All(Px(look.RadiusMedium));
            Paint.Shadow(drawList, rect, radius, look.CornerStyle, look.ShadowColor.MultiplyAlpha(lift), Px(look.SpaceLarge), new Vector2(0f, Px(look.SpaceExtraSmall) * lift));
            Paint.Material(drawList, rect, radius, look.CornerStyle, look.PanelMaterial, look, Frame.Glass, Frame.Scale, lift);
            ContrastBorder(drawList, rect, radius, look.CornerStyle, row.Disabled);
        }

        DrawRowWash(drawList, look, rect, motion.Hover.Current * (1f - lift), row.Held && lift <= 0f ? 1f : 0f);
        var padding = Px(look.SpaceLarge);
        var gap = Px(look.SpaceMedium);
        var grip = ReorderGripWidth(look);
        var tile = icon.IsEmpty ? 0f : Px(look.ControlHeightSmall + look.SpaceExtraSmall);
        var titleX = rect.X + padding + grip + gap + (tile > 0f ? tile + gap : 0f);
        if (separator && lift <= 0f)
        {
            Paint.Hairline(drawList, new Vector2(titleX, rect.Y), new Vector2(rect.Max.X, rect.Y), Accessible.Separator(look));
        }

        var gripInk = row.Hovered || row.Held ? look.SecondaryLabel : look.TertiaryLabel;
        TextPaint.Icon(drawList, new Vector2(rect.X + padding + grip * 0.5f, rect.Center.Y), ReorderGripGlyph, Px(look.Type.ScaledSize(TextRole.Icon)), Dimmed(gripInk, row.Disabled), look);
        if (tile > 0f)
        {
            DrawIconTile(drawList, look, new Vector2(rect.X + padding + grip + gap + tile * 0.5f, rect.Center.Y), tile, icon, look.Accent, row.Disabled);
        }

        var titleBox = new Rect(new Vector2(titleX, rect.Y), new Vector2(MathF.Max(titleX, rect.Max.X - padding), rect.Max.Y));
        TextPaint.DrawInBox(drawList, titleBox, label, TextRole.Body, Dimmed(look.Label, row.Disabled), look, Frame.Scale);
        var moved = new Item(rect, row.HitRect, row.Id, row.Hovered, row.Held, row.Clicked, row.KeyboardFocused, row.Disabled);
        DrawFocusRing(drawList, in moved, Corners.All(Px(look.RadiusSmall)), look.CornerStyle);
    }

    private static float ReorderGripWidth(Look look) => Px(look.Type.Size(TextRole.Icon) + look.SpaceSmall);
}

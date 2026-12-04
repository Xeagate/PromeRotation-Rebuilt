using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

public static partial class Gw
{
    private const int TreeStyleColors = 5;
    private const int TreeStyleVars = 2;
    private const float TreeChevronThickness = 1.5f;
    private const ImGuiTreeNodeFlags TreeFlags = ImGuiTreeNodeFlags.SpanAvailWidth | ImGuiTreeNodeFlags.FramePadding | ImGuiTreeNodeFlags.NoAutoOpenOnLog;

    /// <summary>
    /// A tree node through <c>ImGui.TreeNodeEx</c>, so its open state, keyboard navigation and item semantics are
    /// ImGui's, drawn by the Look instead of ImGui's arrow: a row at the Look's row height with a hover wash, a chevron
    /// that springs from pointing right to pointing down on the Look's fast spring, an optional <paramref name="icon"/>
    /// in the accent, the label in body type, and <paramref name="trailing"/> text in the secondary ink at the end.
    /// Text after "##" in the label is part of the id and never drawn. Children indent by the Look's large and small
    /// spacing, so their chevrons sit under the parent's label. Returns true while the node is open; then draw the
    /// children and call <see cref="TreePop"/>.
    /// </summary>
    public static bool TreeNode(ImU8String label, bool defaultOpen = false, ReadOnlySpan<char> icon = default, ImU8String trailing = default)
    {
        SweepOncePerFrame();
        var look = Frame.Look;
        Span<char> labelStack = stackalloc char[ControlsText.StackChars];
        var text = ControlsText.Visible(label.Span, labelStack, out var rented);
        Span<char> trailingStack = stackalloc char[ControlsText.StackChars];
        var trailingText = ControlsText.Decode(trailing.Span, trailingStack, out var trailingRented);
        trailing.Recycle();
        var disabled = IsDisabled();
        PushTreeStyle(look);
        var open = ImGui.TreeNodeEx(label, defaultOpen ? TreeFlags | ImGuiTreeNodeFlags.DefaultOpen : TreeFlags);
        ImGui.PopStyleVar(TreeStyleVars);
        ImGui.PopStyleColor(TreeStyleColors);
        var rect = new Rect(ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        var keyboardFocused = ImGui.IsItemFocused() && ImGui.GetIO().NavVisible;
        var item = new Item(rect, rect, ImGuiP.GetItemID(), ImGui.IsItemHovered(), ImGui.IsItemActive(), false, keyboardFocused, disabled);
        ref var motion = ref MotionFor(item.Id, out var created);
        if (created)
        {
            motion.Value.Snap(open ? 1f : 0f);
        }

        Drive(ref motion.Value, open ? 1f : 0f, look.FastSpring);
        var hover = HoverAmount(ref motion, item.Hovered && !disabled);
        Drive(ref motion.Press, item.Held && !disabled ? 1f : 0f, look.FastSpring);
        if (ImGui.IsRectVisible(rect.Min, rect.Max))
        {
            DrawTreeRow(look, in item, hover, motion.Press.Current, motion.Value.Current, icon, text, trailingText);
        }

        ControlsText.Release(trailingRented);
        ControlsText.Release(rented);
        return open;
    }

    /// <summary>Closes the children of a node <see cref="TreeNode"/> reported open, undoing its indentation.</summary>
    public static void TreePop()
    {
        ImGui.PushStyleVar(ImGuiStyleVar.IndentSpacing, TreeIndent(Frame.Look));
        ImGui.TreePop();
        ImGui.PopStyleVar();
    }

    private static float TreeIndent(Look look) => Px(look.SpaceLarge + look.SpaceSmall);

    private static void PushTreeStyle(Look look)
    {
        var padding = MathF.Max(0f, (Px(look.RowHeight) - ImGui.GetFontSize()) * 0.5f);
        ImGui.PushStyleColor(ImGuiCol.Text, 0u);
        ImGui.PushStyleColor(ImGuiCol.Header, 0u);
        ImGui.PushStyleColor(ImGuiCol.HeaderHovered, 0u);
        ImGui.PushStyleColor(ImGuiCol.HeaderActive, 0u);
        ImGui.PushStyleColor(ImGuiCol.NavHighlight, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(0f, padding));
        ImGui.PushStyleVar(ImGuiStyleVar.IndentSpacing, TreeIndent(look));
    }

    private static void DrawTreeRow(Look look, in Item item, float hover, float press, float open, ReadOnlySpan<char> icon, ReadOnlySpan<char> label, ReadOnlySpan<char> trailing)
    {
        var scale = Frame.Scale;
        var drawList = ImGui.GetWindowDrawList();
        var rect = item.Rect;
        var disabled = item.Disabled;
        var radius = Corners.All(Px(look.RadiusSmall));
        Paint.Fill(drawList, rect, radius, look.CornerStyle, look.SecondaryFill.MultiplyAlpha(hover));
        Paint.Fill(drawList, rect, radius, look.CornerStyle, look.Fill.MultiplyAlpha(press));
        var inset = Px(look.SpaceSmall);
        var chevronBox = Px(look.SpaceLarge);
        var chevronCenter = new Vector2(rect.X + inset + chevronBox * 0.5f, rect.Center.Y);
        DrawTreeChevron(drawList, chevronCenter, Px(look.SpaceSmall), TreeChevron.OpenAngle(open), Dimmed(look.SecondaryLabel, disabled));
        var x = rect.X + inset + chevronBox + inset;
        if (!icon.IsEmpty)
        {
            var iconSize = Px(look.Type.ScaledSize(TextRole.Icon));
            TextPaint.Icon(drawList, new Vector2(x + iconSize * 0.5f, rect.Center.Y), icon, iconSize, Dimmed(look.Accent, disabled), look);
            x += iconSize + inset;
        }

        var right = rect.Max.X - inset;
        if (!trailing.IsEmpty)
        {
            var trailingWidth = MathF.Min(TextPaint.Measure(trailing, TextRole.Body, look, scale).X, MathF.Max(0f, right - x));
            var trailingBox = new Rect(new Vector2(right - trailingWidth, rect.Y), new Vector2(right, rect.Max.Y));
            TextPaint.DrawInBox(drawList, trailingBox, trailing, TextRole.Body, Dimmed(look.SecondaryLabel, disabled), look, scale, TextAlign.End);
            right -= trailingWidth + inset;
        }

        if (right > x && !label.IsEmpty)
        {
            var labelBox = new Rect(new Vector2(x, rect.Y), new Vector2(right, rect.Max.Y));
            TextPaint.DrawInBox(drawList, labelBox, label, TextRole.Body, Dimmed(look.Label, disabled), look, scale);
        }

        FocusRing(drawList, in item, radius, look.CornerStyle);
    }

    private static void DrawTreeChevron(ImDrawListPtr drawList, Vector2 center, float width, float angle, Color color)
    {
        if (drawList.IsNull || !color.IsVisible || width <= 0f)
        {
            return;
        }

        Span<Vector2> points = stackalloc Vector2[TreeChevron.PointCount];
        TreeChevron.Write(center, width, angle, points);
        drawList.AddPolyline(ref points[0], points.Length, color.ToAbgr(), ImDrawFlags.None, Px(TreeChevronThickness));
    }
}

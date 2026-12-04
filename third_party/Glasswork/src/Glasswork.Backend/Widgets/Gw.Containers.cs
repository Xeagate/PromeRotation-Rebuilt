using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

public static partial class Gw
{
    private const float MinTitleWidthInRows = 2f;
    private const float RowAdjacencyTolerance = 0.5f;
    private const float UnmovedCursorTolerance = 0.5f;
    private const int MaxOpenRows = 8;

    private static readonly ContentContainerStack Containers = new();
    private static readonly OpenRow[] OpenRows = new OpenRow[MaxOpenRows];
    private static readonly IdOrdinals RowOrdinals = new();
    private static int openRowCount;
    private static int openRowOverflow;

    private readonly record struct OpenRow(uint Id, float Bottom, int Scopes);

    private readonly record struct RowPlacement(float Left, float Top, float Width, float PreviousBottom)
    {
        public bool FollowsRow => !float.IsNaN(PreviousBottom);
    }

    /// <summary>
    /// Opens a grouped section: an optional header in uppercase footnote type, then a card on the Look's panel
    /// material with the large radius whose content is inset by the Look's large spacing. Rows inside span the whole
    /// card and get hairline separators inset to their titles; an optional footer in footnote type follows the card.
    /// Pushes an ImGui id scope for its content. Returns false when nothing inside can be visible (the section starts
    /// below the window's clip): skip the content then and the section keeps the height it had when last drawn, or
    /// draw it anyway and it is measured as usual. Always pair it with <see cref="EndSection"/>. Sections and cards
    /// split the window draw list into channels, so do not open one inside a region you split yourself.
    /// </summary>
    public static bool BeginSection(ImU8String header = default, ImU8String footer = default)
    {
        var look = Frame.Look;
        Span<char> headerStack = stackalloc char[ContentChars.StackLength];
        using var headerChars = new ContentChars(header.Span, headerStack);
        Span<char> footerStack = stackalloc char[ContentChars.StackLength];
        using var footerChars = new ContentChars(footer.Span, footerStack);
        footer.Recycle();
        if (!Containers.TryBegin())
        {
            header.Recycle();
            return true;
        }

        if (header.IsEmpty)
        {
            header.Recycle();
            ImGui.PushID((nint)NextAnonymousOrdinal());
        }
        else
        {
            ImGui.PushID(header);
        }

        var drawList = ImGui.GetWindowDrawList();
        DrawSectionHeader(drawList, look, headerChars.Span);
        return OpenContainer(drawList, look, Px(look.SpaceLarge), Px(look.SpaceSmall), look.PanelMaterial, Px(look.RadiusLarge), footerChars.Span);
    }

    /// <summary>Closes the section opened by <see cref="BeginSection"/>, drawing its card behind the content and its footer below.</summary>
    public static void EndSection()
    {
        if (!Containers.TryClose())
        {
            return;
        }

        CloseContainer(true);
    }

    /// <summary>
    /// A tappable list row: a title in body type with an optional footnote subtitle under it, an optional icon in a
    /// tinted tile on the left, a trailing value in secondary ink and a disclosure chevron on the right. The subtitle
    /// wraps to at most two lines, and the row grows by one line when it takes the second. The whole row is one hit
    /// area that washes on hover and press. Inside a section or card the row spans the card. Returns true on click,
    /// like <c>ImGui.Button</c>. A row is keyed by its title and its order among the rows with the same title in the
    /// same id scope this frame, so two rows titled alike keep their own state as long as they are drawn in a stable
    /// order; a non-empty <paramref name="id"/> keys the row instead of the title.
    /// </summary>
    public static bool Row(ImU8String title, ImU8String subtitle = default, ImU8String value = default, ReadOnlySpan<char> icon = default, Color? iconTint = null, bool chevron = false, ImU8String id = default)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        Span<char> titleStack = stackalloc char[ContentChars.StackLength];
        using var titleChars = new ContentChars(title.Span, titleStack);
        Span<char> subtitleStack = stackalloc char[ContentChars.StackLength];
        using var subtitleChars = new ContentChars(subtitle.Span, subtitleStack);
        subtitle.Recycle();
        Span<char> valueStack = stackalloc char[ContentChars.StackLength];
        using var valueChars = new ContentChars(value.Span, valueStack);
        value.Recycle();
        var placement = PlaceRow();
        var padding = Px(look.SpaceLarge);
        var gap = Px(look.SpaceMedium);
        var tile = icon.IsEmpty ? 0f : Px(look.ControlHeightSmall + look.SpaceExtraSmall);
        var chevronWidth = chevron ? Px(look.SpaceSmall) : 0f;
        var valueWidth = valueChars.IsEmpty ? 0f : TextPaint.Measure(valueChars.Span, TextRole.Body, look, scale).X;
        var layout = ContentRowLayout.Compute(placement.Left, placement.Width, padding, tile, gap, valueWidth, chevronWidth, Px(look.RowHeight) * MinTitleWidthInRows);
        var subtitleLines = SubtitleLines(look, scale, subtitleChars.Span, layout.TitleWidth);
        var height = RowHeightFor(look, scale, subtitleLines, !icon.IsEmpty);
        ImGui.SetCursorScreenPos(new Vector2(placement.Left, placement.Top));
        var item = ReserveRow(title, id, new Vector2(placement.Width, height));
        ref var motion = ref MotionFor(item.Id);
        var hover = HoverAmount(ref motion, item.Hovered && !item.Disabled);
        Drive(ref motion.Press, item.Held && !item.Disabled ? 1f : 0f, look.FastSpring);
        var drawList = ImGui.GetWindowDrawList();
        var rect = item.Rect;
        DrawRowWash(drawList, look, rect, hover, motion.Press.Current);
        DrawRowSeparator(drawList, look, rect, placement, layout.TitleX);
        if (!icon.IsEmpty)
        {
            DrawIconTile(drawList, look, new Vector2(rect.X + padding + tile * 0.5f, rect.Center.Y), tile, icon, iconTint ?? look.Accent, item.Disabled);
        }

        DrawRowTitles(drawList, look, rect, layout.TitleX, layout.TitleWidth, titleChars.Span, subtitleChars.Span, subtitleLines, item.Disabled);
        if (layout.ShowsValue)
        {
            var valueBox = new Rect(new Vector2(layout.ValueX, rect.Y), new Vector2(layout.ValueX + layout.ValueWidth, rect.Max.Y));
            TextPaint.DrawInBox(drawList, valueBox, valueChars.Span, TextRole.Body, Dimmed(look.SecondaryLabel, item.Disabled), look, scale, TextAlign.End);
        }

        if (chevron)
        {
            DrawChevron(drawList, new Vector2(layout.ChevronX + chevronWidth * 0.5f, rect.Center.Y), chevronWidth, Dimmed(look.TertiaryLabel, item.Disabled), false);
        }

        FocusRing(drawList, in item, Corners.All(Px(look.RadiusSmall)), look.CornerStyle);
        RegisterRow(rect.Max.Y);
        return item.Clicked && !item.Disabled;
    }

    /// <summary>
    /// Opens a row whose trailing content is whatever is drawn before <see cref="EndRow"/>: a Toggle, a Slider of a
    /// fixed width, a Button. The title block sits on the left and the trailing content is placed on the same line,
    /// right-aligned and vertically centred on a whole pixel, using the size it took the previous frame (its height
    /// kept in whole pixels, so the placement settles instead of moving by a pixel every few frames). The subtitle
    /// wraps to at most two lines, and the row grows by one line when it takes the second. Inside a section or card
    /// the row spans the card and gets the section's separators. The row and what it holds are keyed like
    /// <see cref="Row"/>: by the title and its order among the rows with the same title in the same id scope this
    /// frame, or by a non-empty <paramref name="id"/>.
    /// </summary>
    public static void BeginRow(ImU8String title, ImU8String subtitle = default, ImU8String id = default)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        Span<char> titleStack = stackalloc char[ContentChars.StackLength];
        using var titleChars = new ContentChars(title.Span, titleStack);
        Span<char> subtitleStack = stackalloc char[ContentChars.StackLength];
        using var subtitleChars = new ContentChars(subtitle.Span, subtitleStack);
        subtitle.Recycle();
        if (openRowCount >= MaxOpenRows)
        {
            title.Recycle();
            id.Recycle();
            openRowOverflow++;
            return;
        }

        var scopes = PushRowScope(title, id);
        var rowId = ImGui.GetID("##gw.row"u8);
        var placement = PlaceRow();
        ref var memory = ref MotionFor(rowId);
        var trailing = ContentRowMemory.Recall(in memory);
        var padding = Px(look.SpaceLarge);
        var gap = Px(look.SpaceMedium);
        var layout = ContentRowLayout.Compute(placement.Left, placement.Width, padding, 0f, gap, trailing.X, 0f, Px(look.RowHeight) * MinTitleWidthInRows);
        var subtitleLines = SubtitleLines(look, scale, subtitleChars.Span, layout.TitleWidth);
        var height = RowHeightFor(look, scale, subtitleLines, false);
        var drawList = ImGui.GetWindowDrawList();
        ImGui.SetCursorScreenPos(new Vector2(placement.Left, placement.Top));
        ImGui.Dummy(new Vector2(placement.Width, height));
        var rect = Rect.FromSize(new Vector2(placement.Left, placement.Top), new Vector2(placement.Width, height));
        DrawRowSeparator(drawList, look, rect, placement, layout.TitleX);
        DrawRowTitles(drawList, look, rect, layout.TitleX, layout.TitleWidth, titleChars.Span, subtitleChars.Span, subtitleLines, IsDisabled());
        var trailingLeft = rect.Max.X - padding - trailing.X;
        var trailingTop = ContentRowMemory.TrailingTop(rect.Y, height, trailing.Y);
        ImGui.SameLine(0f, 0f);
        ImGui.SetCursorScreenPos(new Vector2(trailingLeft, trailingTop));
        ImGui.BeginGroup();
        OpenRows[openRowCount] = new OpenRow(rowId, rect.Max.Y, scopes);
        openRowCount++;
    }

    /// <summary>Closes the row opened by <see cref="BeginRow"/>, remembering the trailing content's size for the next frame and moving the cursor below the row.</summary>
    public static void EndRow()
    {
        if (openRowOverflow > 0)
        {
            openRowOverflow--;
            return;
        }

        if (openRowCount == 0)
        {
            return;
        }

        ImGui.EndGroup();
        openRowCount--;
        var row = OpenRows[openRowCount];
        ref var memory = ref MotionFor(row.Id);
        ContentRowMemory.Remember(ref memory, ImGui.GetItemRectSize());
        var bottom = MathF.Max(row.Bottom, ImGui.GetItemRectMax().Y);
        MoveCursorBelowRow(bottom);
        RegisterRow(bottom);
        for (var scope = 0; scope < row.Scopes; scope++)
        {
            ImGui.PopID();
        }
    }

    private static Item ReserveRow(ImU8String title, ImU8String id, Vector2 size)
    {
        if (!id.IsEmpty)
        {
            title.Recycle();
            return Reserve(id, size);
        }

        id.Recycle();
        var ordinal = RowOrdinals.Next(Frame.FrameIndex, ImGui.GetID(title.Span));
        if (ordinal == 1)
        {
            return Reserve(title, size);
        }

        ImGui.PushID((nint)ordinal);
        var item = Reserve(title, size);
        ImGui.PopID();
        return item;
    }

    private static int PushRowScope(ImU8String title, ImU8String id)
    {
        if (!id.IsEmpty)
        {
            title.Recycle();
            ImGui.PushID(id);
            return 1;
        }

        id.Recycle();
        ImGui.PushID(title);
        var ordinal = RowOrdinals.Next(Frame.FrameIndex, ImGui.GetID("##gw.row"u8));
        if (ordinal == 1)
        {
            return 1;
        }

        ImGui.PushID((nint)ordinal);
        return 2;
    }

    private static void MoveCursorBelowRow(float bottom)
    {
        var window = ImGuiP.GetCurrentWindow();
        var reached = window.DC.CursorMaxPos.Y;
        var lineStart = ImGui.GetCursorScreenPos().X;
        ImGui.SetCursorScreenPos(new Vector2(lineStart, bottom + ImGui.GetStyle().ItemSpacing.Y));
        window.DC.CursorMaxPos.Y = MathF.Max(reached, bottom);
    }

    /// <summary>
    /// Opens a padded card on the Look's panel material, or on the material given, with the large radius. The padding
    /// is in logical units; zero takes the Look's large spacing. Pushes an ImGui id scope for its content. Returns
    /// false when nothing inside can be visible, as <see cref="BeginSection"/> does: skip the content then and the card
    /// keeps its last height, or draw it anyway and it is measured. Always pair it with <see cref="EndCard"/>.
    /// </summary>
    public static bool BeginCard(float padding = 0f, MaterialSpec? material = null)
    {
        var look = Frame.Look;
        if (!Containers.TryBegin())
        {
            return true;
        }

        ImGui.PushID((nint)NextAnonymousOrdinal());
        var inset = padding > 0f ? Px(padding) : Px(look.SpaceLarge);
        var spec = material ?? look.PanelMaterial;
        return OpenContainer(ImGui.GetWindowDrawList(), look, inset, inset, in spec, Px(look.RadiusLarge), ReadOnlySpan<char>.Empty);
    }

    /// <summary>Closes the card opened by <see cref="BeginCard"/>, drawing it behind the content.</summary>
    public static void EndCard()
    {
        if (!Containers.TryClose())
        {
            return;
        }

        CloseContainer(false);
    }

    private static void DrawSectionHeader(ImDrawListPtr drawList, Look look, ReadOnlySpan<char> header)
    {
        if (header.IsEmpty)
        {
            return;
        }

        Span<char> upper = stackalloc char[ContentChars.StackLength];
        var source = header.Length > upper.Length ? header[..upper.Length] : header;
        var length = source.ToUpperInvariant(upper);
        var text = length > 0 ? upper[..length] : source;
        var spacingY = ImGui.GetStyle().ItemSpacing.Y;
        var lineHeight = TextPaint.LineHeight(TextRole.Footnote, look, Frame.Scale);
        var origin = ImGui.GetCursorScreenPos();
        var width = MathF.Max(ImGui.GetContentRegionAvail().X, 1f);
        var inset = Px(look.SpaceLarge);
        var box = new Rect(new Vector2(origin.X + inset, origin.Y), new Vector2(origin.X + width, origin.Y + lineHeight));
        var disabled = IsDisabled();
        ImGui.Dummy(new Vector2(width, lineHeight + MathF.Max(0f, Px(look.SpaceSmall) - spacingY)));
        TextPaint.DrawInBox(drawList, box, text, TextRole.Footnote, Dimmed(look.SecondaryLabel, disabled), look, Frame.Scale);
    }

    private static unsafe bool OpenContainer(ImDrawListPtr drawList, Look look, float horizontalPadding, float verticalPadding, in MaterialSpec material, float radius, ReadOnlySpan<char> footer)
    {
        var window = ImGuiP.GetCurrentWindow();
        var cursor = ImGui.GetCursorScreenPos();
        var width = MathF.Max(ImGui.GetContentRegionAvail().X, 1f);
        var handle = (nint)drawList.Handle;
        var parentHandle = (nint)0;
        var parentChain = -1;
        if (Containers.Depth > 1)
        {
            ref var parent = ref Containers.Parent;
            parentHandle = parent.DrawList;
            parentChain = parent.ChainDepth;
        }

        ref var container = ref Containers.Current;
        container.Id = ImGui.GetID("##gw.container"u8);
        container.DrawList = handle;
        container.IsRoot = parentHandle != handle;
        container.ChainDepth = container.IsRoot ? 0 : parentChain + 1;
        container.Left = cursor.X;
        container.Top = cursor.Y;
        container.Width = width;
        container.ContentTop = cursor.Y + verticalPadding;
        container.HorizontalPadding = horizontalPadding;
        container.VerticalPadding = verticalPadding;
        container.Radius = radius;
        container.Material = material;
        container.SavedWorkRight = window.WorkRect.Max.X;
        container.SavedContentRight = window.ContentRegionRect.Max.X;
        var footerBuffer = Containers.CurrentFooter;
        container.FooterLength = Math.Min(footer.Length, footerBuffer.Length);
        footer[..container.FooterLength].CopyTo(footerBuffer);
        if (container.IsRoot)
        {
            drawList.ChannelsSplit(ContentContainerStack.ChannelCount);
            drawList.ChannelsSetCurrent(ContentContainerStack.ContentChannel);
        }

        window.WorkRect.Max.X -= horizontalPadding;
        window.ContentRegionRect.Max.X -= horizontalPadding;
        ImGui.Indent(horizontalPadding);
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + verticalPadding);
        if (cursor.Y <= window.ClipRect.Max.Y)
        {
            return true;
        }

        container.Skipped = true;
        return false;
    }

    private static void ReserveRememberedContent(uint id, float width)
    {
        ref var memory = ref MotionFor(id);
        var height = ContentHeightMemory.Recall(in memory);
        if (height <= 0f)
        {
            return;
        }

        ImGui.Dummy(new Vector2(width, height));
    }

    private static unsafe void CloseContainer(bool section)
    {
        var look = Frame.Look;
        var window = ImGuiP.GetCurrentWindow();
        var drawList = ImGui.GetWindowDrawList();
        ref var container = ref Containers.Current;
        var sameDrawList = (nint)drawList.Handle == container.DrawList;
        if (container.Skipped && ImGui.GetCursorScreenPos().Y <= container.ContentTop + UnmovedCursorTolerance)
        {
            ReserveRememberedContent(container.Id, MathF.Max(1f, container.Width - 2f * container.HorizontalPadding));
        }

        var contentBottom = MathF.Max(container.ContentTop, window.DC.CursorMaxPos.Y);
        ref var memory = ref MotionFor(container.Id);
        ContentHeightMemory.Remember(ref memory, contentBottom - container.ContentTop);
        ImGui.Unindent(container.HorizontalPadding);
        window.WorkRect.Max.X = container.SavedWorkRight;
        window.ContentRegionRect.Max.X = container.SavedContentRight;
        var card = new Rect(new Vector2(container.Left, container.Top), new Vector2(container.Left + container.Width, contentBottom + container.VerticalPadding));
        if (sameDrawList)
        {
            DrawContainerBackground(drawList, look, in container, card);
            if (container.IsRoot)
            {
                drawList.ChannelsMerge();
            }
        }

        ImGui.SetCursorScreenPos(new Vector2(container.Left, contentBottom));
        ImGui.Dummy(new Vector2(container.Width, container.VerticalPadding));
        if (section)
        {
            DrawSectionFooter(drawList, look, Containers.CurrentFooter[..container.FooterLength], container.Left, container.Width);
        }

        Containers.Pop();
        ImGui.PopID();
    }

    private static void DrawContainerBackground(ImDrawListPtr drawList, Look look, in ContentContainer container, Rect card)
    {
        drawList.ChannelsSetCurrent(Math.Min(container.ChainDepth, ContentContainerStack.BackgroundChannels - 1));
        var radius = Corners.All(container.Radius);
        Paint.Shadow(drawList, card, radius, look.CornerStyle, look.ShadowColor, Px(look.SpaceMedium), new Vector2(0f, Px(look.SpaceExtraSmall) * 0.5f));
        Paint.Material(drawList, card, radius, look.CornerStyle, in container.Material, look, Frame.Glass, Frame.Scale);
        Paint.Stroke(drawList, card, radius, look.CornerStyle, look.PanelBorder, Px(look.PanelBorderWidth));
        drawList.ChannelsSetCurrent(ContentContainerStack.ContentChannel);
    }

    private static void DrawSectionFooter(ImDrawListPtr drawList, Look look, ReadOnlySpan<char> footer, float left, float width)
    {
        var spacingY = ImGui.GetStyle().ItemSpacing.Y;
        if (!footer.IsEmpty)
        {
            var inset = Px(look.SpaceLarge);
            var origin = ImGui.GetCursorScreenPos();
            var top = origin.Y + MathF.Max(0f, Px(look.SpaceSmall) - spacingY);
            var lineHeight = TextPaint.LineHeight(TextRole.Footnote, look, Frame.Scale);
            var box = Rect.FromSize(new Vector2(left + inset, top), new Vector2(MathF.Max(1f, width - 2f * inset), lineHeight));
            var height = TextPaint.DrawWrapped(drawList, box, footer, TextRole.Footnote, Dimmed(look.SecondaryLabel, IsDisabled()), look, Frame.Scale);
            ImGui.SetCursorScreenPos(new Vector2(left, origin.Y));
            ImGui.Dummy(new Vector2(width, top - origin.Y + height));
        }

        ImGui.Dummy(new Vector2(0f, MathF.Max(0f, Px(look.SpaceExtraLarge) - 2f * spacingY)));
    }

    private static unsafe RowPlacement PlaceRow()
    {
        var cursor = ImGui.GetCursorScreenPos();
        if (!Containers.IsEmpty)
        {
            ref var container = ref Containers.Current;
            if (container.DrawList == (nint)ImGui.GetWindowDrawList().Handle)
            {
                var spacingY = ImGui.GetStyle().ItemSpacing.Y;
                var adjacent = !float.IsNaN(container.LastRowBottom) && MathF.Abs(cursor.Y - spacingY - container.LastRowBottom) <= RowAdjacencyTolerance;
                return new RowPlacement(container.Left, cursor.Y, container.Width, adjacent ? container.LastRowBottom : float.NaN);
            }
        }

        return new RowPlacement(cursor.X, cursor.Y, MathF.Max(ImGui.GetContentRegionAvail().X, 1f), float.NaN);
    }

    private static unsafe void RegisterRow(float bottom)
    {
        if (Containers.IsEmpty)
        {
            return;
        }

        ref var container = ref Containers.Current;
        if (container.DrawList != (nint)ImGui.GetWindowDrawList().Handle)
        {
            return;
        }

        container.LastRowBottom = bottom;
    }

    private static float RowHeightFor(Look look, float scale, int subtitleLines, bool hasIcon) =>
        ContentRowText.Height(Px(look.RowHeight), TextPaint.LineHeight(TextRole.Body, look, scale), TextPaint.LineHeight(TextRole.Footnote, look, scale),
            subtitleLines, hasIcon ? Px(look.ControlHeightSmall + look.SpaceExtraSmall) : 0f, Px(look.SpaceSmall));

    private static int SubtitleLines(Look look, float scale, ReadOnlySpan<char> subtitle, float width) =>
        ContentRowText.SubtitleLines(subtitle, width, TextPaint.MeasurerFor(TextRole.Footnote, look, scale));

    private static void DrawRowWash(ImDrawListPtr drawList, Look look, Rect rect, float hover, float press)
    {
        if (hover <= 0f && press <= 0f)
        {
            return;
        }

        var inset = Px(look.SpaceExtraSmall);
        var wash = new Rect(new Vector2(rect.X + inset, rect.Y), new Vector2(rect.Max.X - inset, rect.Max.Y));
        var radius = Corners.All(Px(look.RadiusSmall));
        Paint.Fill(drawList, wash, radius, look.CornerStyle, look.SecondaryFill.MultiplyAlpha(hover));
        Paint.Fill(drawList, wash, radius, look.CornerStyle, look.Fill.MultiplyAlpha(press));
    }

    private static void DrawRowSeparator(ImDrawListPtr drawList, Look look, Rect rect, RowPlacement placement, float titleX)
    {
        if (!placement.FollowsRow)
        {
            return;
        }

        var y = (placement.PreviousBottom + rect.Y) * 0.5f;
        Paint.Hairline(drawList, new Vector2(titleX, y), new Vector2(rect.Max.X, y), Accessible.Separator(look));
    }

    private static void DrawRowTitles(ImDrawListPtr drawList, Look look, Rect rect, float titleX, float titleWidth, ReadOnlySpan<char> title, ReadOnlySpan<char> subtitle, int subtitleLines, bool disabled)
    {
        if (titleWidth <= 0f)
        {
            return;
        }

        var scale = Frame.Scale;
        var titleHeight = TextPaint.LineHeight(TextRole.Body, look, scale);
        var subtitleHeight = subtitleLines * TextPaint.LineHeight(TextRole.Footnote, look, scale);
        var top = rect.Y + (rect.Height - titleHeight - subtitleHeight) * 0.5f;
        var titleBox = new Rect(new Vector2(titleX, top), new Vector2(titleX + titleWidth, top + titleHeight));
        TextPaint.DrawInBox(drawList, titleBox, title, TextRole.Body, Dimmed(look.Label, disabled), look, scale);
        if (subtitleLines == 0)
        {
            return;
        }

        var subtitleBox = new Rect(new Vector2(titleX, top + titleHeight), new Vector2(titleX + titleWidth, top + titleHeight + subtitleHeight));
        TextPaint.DrawWrapped(drawList, subtitleBox, subtitle, TextRole.Footnote, Dimmed(look.SecondaryLabel, disabled), look, scale, ContentRowText.MaxSubtitleLines);
    }

    private static void DrawIconTile(ImDrawListPtr drawList, Look look, Vector2 center, float size, ReadOnlySpan<char> glyph, Color tint, bool disabled)
    {
        var tile = Rect.FromCenter(center, new Vector2(size, size));
        var radius = Corners.All(Px(look.RadiusSmall));
        Paint.Fill(drawList, tile, radius, look.CornerStyle, Dimmed(tint, disabled));
        ContrastBorder(drawList, tile, radius, look.CornerStyle, disabled);
        TextPaint.Icon(drawList, center, glyph, Px(look.Type.ScaledSize(TextRole.Icon)), Dimmed(InkOver(tint), disabled), look);
    }
}

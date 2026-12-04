using System;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;
using Glasswork.Layout;
using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>
/// Grouped list sections and their rows: a header, a card on the Look's panel material that clips its rows, a
/// footer; rows at the Look's row height with an icon tile, a title, a subtitle, a trailing value and a chevron, a
/// press wash, and an inset hairline above every row after the first. Rows also work outside a section, without
/// hairlines, so a virtual list can draw them.
/// </summary>
public static class ListRows
{
    /// <summary>The fraction of its tint the icon tile is filled with behind the glyph.</summary>
    public const float TileTintAmount = 0.2f;

    /// <summary>The thickness of a hairline, in pixels whatever the scale.</summary>
    public const float HairlinePixels = 1f;

    // Font Awesome's chevron-right, the disclosure glyph in the icon font Dalamud ships.
    private const char ChevronCodepoint = (char)0xF054;

    // Font Awesome's grip-lines, the drag handle of a reorderable row.
    private const char GripCodepoint = (char)0xF7A4;

    private const float LiftVisible = 0.001f;

    private static Surface? openSurface;
    private static int openFrame;
    private static int rowCount;

    private static ReadOnlySpan<char> ChevronGlyph => [ChevronCodepoint];

    private static ReadOnlySpan<char> GripGlyph => [GripCodepoint];

    /// <summary>
    /// Opens a section: a header in footnote type when given, then the card the rows go into, styled from
    /// <paramref name="style"/> with the Look's panel material and large radius where the style leaves them unset.
    /// Dispose the scope to close the card and declare the footer. Sections do not nest.
    /// </summary>
    public static ListSectionScope BeginSection(Surface surface, ReadOnlySpan<char> header = default, ReadOnlySpan<char> footer = default, in BoxStyle style = default)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (IsSectionOpen(surface))
        {
            throw new InvalidOperationException("List sections do not nest: dispose the open section before beginning another.");
        }

        var look = surface.Look;
        var sectionStyle = default(BoxStyle);
        sectionStyle.Spacing = look.SpaceSmall;
        var section = surface.Column(in sectionStyle);
        if (!header.IsEmpty)
        {
            DeclareCaption(surface, look, header);
        }

        var card = surface.Column(CardStyle(look, in style));
        openSurface = surface;
        openFrame = surface.Frame;
        rowCount = 0;
        return new ListSectionScope(surface, section, card, footer);
    }

    /// <summary>
    /// A focusable row: the icon in a tile tinted with <paramref name="iconTint"/> (the accent by default), the title
    /// in body type over the subtitle in footnote type, the value in secondary ink at the trailing edge and a chevron
    /// after it when asked. Returns true when the row was clicked.
    /// </summary>
    public static bool Row(Surface surface, ReadOnlySpan<char> title, ReadOnlySpan<char> subtitle = default, ReadOnlySpan<char> value = default, ReadOnlySpan<char> icon = default, Color? iconTint = null, bool chevron = false)
    {
        ArgumentNullException.ThrowIfNull(surface);
        var look = surface.Look;
        using (OpenRow(surface, look, title, subtitle, icon, iconTint, out var state))
        {
            if (!value.IsEmpty)
            {
                surface.Text(value, TextRole.Body, look.SecondaryLabel, TextAlign.End, 1);
            }

            if (chevron)
            {
                surface.Icon(ChevronGlyph, look.Type.Size(TextRole.Footnote), look.TertiaryLabel);
            }

            return state.Clicked;
        }
    }

    /// <summary>The same row with its trailing content left to the caller, declared before the scope is disposed: a pill, a toggle through an embed.</summary>
    [SuppressMessage("ApiDesign", "RS0027", Justification = "The longer overload ends in an out parameter, so no call can bind to the other one by accident; this one keeps the optional parameters callers already omit.")]
    public static NodeScope BeginRow(Surface surface, ReadOnlySpan<char> title, ReadOnlySpan<char> subtitle = default, ReadOnlySpan<char> icon = default, Color? iconTint = null)
    {
        ArgumentNullException.ThrowIfNull(surface);
        return OpenRow(surface, surface.Look, title, subtitle, icon, iconTint, out _);
    }

    /// <summary>
    /// The row with its trailing content left to the caller, reporting its interaction: <paramref name="state"/> is what
    /// the surface resolved for the row last frame, so a row with trailing content acts on its own click
    /// (<see cref="NodeState.Clicked"/>, which includes <see cref="NavKeys.Activate"/> on the focused row) as
    /// <see cref="Row"/> does. Pass <c>default</c> for a subtitle or an icon and <c>null</c> for a tint the row does without.
    /// </summary>
    public static NodeScope BeginRow(Surface surface, ReadOnlySpan<char> title, ReadOnlySpan<char> subtitle, ReadOnlySpan<char> icon, Color? iconTint, out NodeState state)
    {
        ArgumentNullException.ThrowIfNull(surface);
        return OpenRow(surface, surface.Look, title, subtitle, icon, iconTint, out state);
    }

    /// <summary>
    /// Opens a reorderable list over <paramref name="order"/>, the caller's order of its entries (each a distinct
    /// number, typically an index into the caller's data): the rows declared with <see cref="Row"/> or
    /// <see cref="BeginRow(Surface, ReadOnlySpan{char}, ReadOnlySpan{char}, ReadOnlySpan{char}, Color?, out NodeState)"/> before the scope is disposed stand for <c>order[0]</c>, <c>order[1]</c> and so on, in a
    /// section or a column without spacing, or one per item inside a <see cref="VirtualList"/> declared in the scope.
    /// Each row is keyed by its entry, so its state and its focus follow it, and gains a grip at its leading edge.
    /// Pressing the grip lifts the row at once, pressing the row lifts it once the press has moved past the drag slop:
    /// the lifted row follows the pointer over the others with the Look's shadow and a backdrop grown by its
    /// <c>HoverLift</c>, the rows it passes spring aside on the Look's <c>Spring</c>, and releasing drops it; a virtual
    /// list scrolls while the lifted row is held near its edges. Alt and the up or down arrow move the focused row one
    /// place. Every move lands in <paramref name="order"/> when the next frame opens the list, and the returned scope's
    /// <see cref="ListReorderScope.Changed"/> reports it. Reorderable lists do not nest.
    /// </summary>
    public static ListReorderScope Reorderable(Surface surface, Span<int> order, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (ListReorder.IsOpen(surface))
        {
            throw new InvalidOperationException("Reorderable lists do not nest: dispose the open one before beginning another.");
        }

        var scope = surface.Key(0, line, file);
        var changed = ListReorder.Open(surface, surface.KeyOf(scope), order);
        return new ListReorderScope(surface, scope, changed);
    }

    /// <summary>A hairline in the Look's separator colour across the parent, starting <paramref name="inset"/> logical pixels in from the leading edge.</summary>
    public static void Separator(Surface surface, float inset = 0f)
    {
        ArgumentNullException.ThrowIfNull(surface);
        DeclareHairline(surface, surface.Look, inset, false);
    }

    internal static void CloseSection(Surface surface, ReadOnlySpan<char> footer)
    {
        if (!footer.IsEmpty)
        {
            DeclareCaption(surface, surface.Look, footer);
        }

        if (!ReferenceEquals(openSurface, surface))
        {
            return;
        }

        openSurface = null;
        rowCount = 0;
    }

    private static bool IsSectionOpen(Surface surface) => ReferenceEquals(openSurface, surface) && openFrame == surface.Frame;

    private static NodeScope OpenRow(Surface surface, Look look, ReadOnlySpan<char> title, ReadOnlySpan<char> subtitle, ReadOnlySpan<char> icon, Color? iconTint, out NodeState state)
    {
        var inSection = IsSectionOpen(surface);
        var rowIndex = inSection ? rowCount++ : 0;
        var style = default(BoxStyle);
        style.Axis = Axis.Horizontal;
        style.Align = Align.Center;
        style.Spacing = look.SpaceMedium;
        style.Padding = Insets.Symmetric(look.SpaceLarge, 0f);
        style.Height = look.RowHeight + (subtitle.IsEmpty ? 0f : look.Type.LineHeight(TextRole.Footnote));
        if (ListReorder.IsOpen(surface))
        {
            return OpenReorderableRow(surface, look, title, subtitle, icon, iconTint, rowIndex > 0, style, out state);
        }

        var scope = surface.Pressable(in style, out state);
        if (state.PressAmount > 0f)
        {
            DeclareWash(surface, look, state.PressAmount);
        }

        if (rowIndex > 0)
        {
            DeclareHairline(surface, look, TitleInset(look, !icon.IsEmpty), true);
        }

        if (!icon.IsEmpty)
        {
            DrawIconTile(surface, look, icon, iconTint ?? look.Accent);
        }

        DrawTitles(surface, look, title, subtitle);
        return scope;
    }

    private static NodeScope OpenReorderableRow(Surface surface, Look look, ReadOnlySpan<char> title, ReadOnlySpan<char> subtitle, ReadOnlySpan<char> icon, Color? iconTint, bool hairline, BoxStyle style, out NodeState state)
    {
        var position = ListReorder.TakePosition();
        var item = ListReorder.ItemAt(position);
        var moves = !ListReorder.InVirtualItem;
        var lifted = ListReorder.IsLifted(surface, item);
        if (moves)
        {
            style.Offset = new Vector2(0f, ListReorder.Displacement(surface, position) / surface.Scale);
            if (!lifted && ListReorder.Animating(surface))
            {
                style.Animate = look.Spring;
            }
        }

        var scope = KeyedRow(surface, item, in style, out state);
        var rowKey = surface.KeyOf(scope);
        var rowPitch = surface.LastRect(rowKey).Height;
        surface.Mark(scope.Node, lifted && moves ? SlotFlags.HoldsDrag | SlotFlags.Raised : SlotFlags.HoldsDrag);
        ListReorder.Track(surface, position, item, rowKey, in state, false, rowPitch);
        DeclareLift(surface, look, rowKey, lifted);
        if (state.PressAmount > 0f && !lifted)
        {
            DeclareWash(surface, look, state.PressAmount);
        }

        if (hairline && !lifted)
        {
            DeclareHairline(surface, look, TitleInset(look, !icon.IsEmpty) + GripWidth(look) + look.SpaceMedium, true);
        }

        DeclareGrip(surface, look, position, item, rowPitch);
        if (!icon.IsEmpty)
        {
            DrawIconTile(surface, look, icon, iconTint ?? look.Accent);
        }

        DrawTitles(surface, look, title, subtitle);
        return scope;
    }

    private static NodeScope KeyedRow(Surface surface, int item, in BoxStyle style, out NodeState state, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "") =>
        surface.KeyedPressable((uint)item, in style, out state, file, line);

    private static float GripWidth(Look look) => look.Type.Size(TextRole.Icon) + look.SpaceSmall;

    private static void DeclareGrip(Surface surface, Look look, int position, int item, float rowPitch)
    {
        var style = default(BoxStyle);
        style.Focusable = false;
        style.Width = GripWidth(look);
        style.Height = Dimension.Fill();
        style.Align = Align.Center;
        style.Justify = Justify.Center;
        using var grip = surface.Pressable(in style, out var gripState);
        surface.Mark(grip.Node, SlotFlags.HoldsDrag);
        ListReorder.Track(surface, position, item, surface.KeyOf(grip), in gripState, true, rowPitch);
        var ink = gripState.Hovered || gripState.Pressed ? look.SecondaryLabel : look.TertiaryLabel;
        surface.Icon(GripGlyph, look.Type.Size(TextRole.Icon), ink);
    }

    private static void DeclareLift(Surface surface, Look look, ulong rowKey, bool lifted)
    {
        ref var lift = ref surface.KeptSpring(0, 0f);
        if (look.ReduceMotion)
        {
            lift.Snap(lifted ? 1f : 0f);
        }
        else
        {
            lift.Retarget(lifted ? 1f : 0f, look.FastSpring);
            lift.Advance(surface.DeltaSeconds);
        }

        var amount = lift.Current;
        if (amount <= LiftVisible)
        {
            return;
        }

        var layout = LayoutStyle.Default;
        layout.Absolute = true;
        layout.Anchor = Anchor.Center;
        var row = surface.LastRect(rowKey);
        var grow = (1f + look.HoverLift * amount) / surface.Scale;
        layout.Width = row.IsEmpty ? Dimension.Fill() : Dimension.Pixels(row.Width * grow);
        layout.Height = row.IsEmpty ? Dimension.Fill() : Dimension.Pixels(row.Height * grow);
        var backdrop = default(BoxStyle);
        backdrop.Layout = layout;
        var opaque = look.ReduceTransparency || look.IncreaseContrast;
        backdrop.Fill = (opaque ? look.SecondaryBackground.WithAlpha(1f) : look.SecondaryBackground).MultiplyAlpha(amount);
        backdrop.Radius = Corners.All(look.RadiusMedium);
        backdrop.Shadow = look.ShadowColor.MultiplyAlpha(amount);
        backdrop.ShadowBlur = look.SpaceLarge;
        backdrop.ShadowOffset = new Vector2(0f, look.SpaceExtraSmall * amount);
        if (look.IncreaseContrast)
        {
            backdrop.Border = look.Separator.WithAlpha(amount);
            backdrop.BorderWidth = HairlinePixels / surface.Scale;
        }

        surface.Decoration(in backdrop);
    }

    private static BoxStyle CardStyle(Look look, in BoxStyle style)
    {
        var card = style;
        if (card.Background.Kind == MaterialKind.None)
        {
            card.Background = look.PanelMaterial;
        }

        if (card.Radius.IsZero)
        {
            card.Radius = Corners.All(look.RadiusLarge);
        }

        card.Clip = true;
        return card;
    }

    private static float TileSize(Look look) => look.ControlHeightSmall + look.SpaceExtraSmall;

    private static float TitleInset(Look look, bool hasIcon) => look.SpaceLarge + (hasIcon ? TileSize(look) + look.SpaceMedium : 0f);

    private static void DeclareCaption(Surface surface, Look look, ReadOnlySpan<char> text)
    {
        var style = default(BoxStyle);
        style.Padding = Insets.Symmetric(look.SpaceLarge, 0f);
        using (surface.Box(in style))
        {
            surface.Text(text, TextRole.Footnote, look.SecondaryLabel);
        }
    }

    private static void DeclareWash(Surface surface, Look look, float amount)
    {
        var wash = default(BoxStyle);
        var layout = LayoutStyle.Default;
        layout.Absolute = true;
        layout.Width = Dimension.Fill();
        layout.Height = Dimension.Fill();
        wash.Layout = layout;
        wash.Fill = look.Fill.MultiplyAlpha(amount);
        surface.Decoration(in wash);
    }

    private static void DeclareHairline(Surface surface, Look look, float inset, bool absolute)
    {
        var wrapper = default(BoxStyle);
        var layout = LayoutStyle.Default;
        layout.Axis = Axis.Horizontal;
        layout.Height = Dimension.Pixels(HairlinePixels / surface.Scale);
        layout.Padding = new Insets(0f, 0f, 0f, inset);
        if (absolute)
        {
            layout.Absolute = true;
            layout.Width = Dimension.Fill();
        }

        wrapper.Layout = layout;
        var line = default(BoxStyle);
        line.Width = Dimension.Fill();
        line.Fill = look.IncreaseContrast ? look.Separator.WithAlpha(1f) : look.Separator;
        using (surface.Box(in wrapper))
        {
            surface.Decoration(in line);
        }
    }

    private static void DrawIconTile(Surface surface, Look look, ReadOnlySpan<char> icon, Color tint)
    {
        var size = TileSize(look);
        var style = default(BoxStyle);
        style.Width = size;
        style.Height = size;
        style.Align = Align.Center;
        style.Justify = Justify.Center;
        style.Radius = Corners.All(look.RadiusSmall);
        style.Fill = tint.MultiplyAlpha(TileTintAmount);
        using (surface.Box(in style))
        {
            surface.Icon(icon, look.Type.Size(TextRole.Icon), tint);
        }
    }

    private static void DrawTitles(Surface surface, Look look, ReadOnlySpan<char> title, ReadOnlySpan<char> subtitle)
    {
        var style = default(BoxStyle);
        style.Width = Dimension.Fill();
        style.Justify = Justify.Center;
        using (surface.Column(in style))
        {
            surface.Text(title, TextRole.Body, look.Label, TextAlign.Start, 1);
            if (!subtitle.IsEmpty)
            {
                surface.Text(subtitle, TextRole.Footnote, look.SecondaryLabel, TextAlign.Start, 1);
            }
        }
    }
}

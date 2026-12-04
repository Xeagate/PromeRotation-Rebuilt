using System;
using System.Numerics;

namespace Glasswork.Backend;

/// <summary>Measures text for <see cref="GameTooltipLayout"/>, in logical units.</summary>
internal interface ITooltipMeasure
{
    /// <summary>The size of <paramref name="text"/> in <paramref name="style"/> wrapped at <paramref name="wrapWidth"/> (0: no wrapping), at most <paramref name="maxLines"/> lines when that is above zero.</summary>
    Vector2 Measure(ReadOnlySpan<char> text, TextStyle style, float wrapWidth, int maxLines);

    /// <summary>The height of one line of <paramref name="style"/>.</summary>
    float LineHeight(TextStyle style);
}

/// <summary>
/// Where every part of a <see cref="GameTooltipContent"/> sits, in logical units from the top-left corner of the
/// card's content (inside its padding). The card is as wide as its widest part, never wider than the Look's
/// <see cref="Look.TooltipMaxWidth"/>: the icon (<see cref="Look.ControlHeightLarge"/> square) leads the header, the
/// badge trails it, and the title (two lines at most) and the subtitle wrap in the column between them; a hairline
/// with <see cref="Look.SpaceSmall"/> on either side parts the header from the stats, whose rows put each label at the
/// leading edge and each value at the trailing edge, <see cref="Look.SpaceLarge"/> apart at least; the description
/// and the footer wrap at the card's width, a small space apart.
/// </summary>
internal readonly struct GameTooltipLayout
{
    /// <summary>The most lines the title and the subtitle take.</summary>
    public const int HeaderMaxLines = 2;

    /// <summary>The title's text style.</summary>
    public static readonly TextStyle TitleStyle = TextRole.Headline;

    /// <summary>The subtitle's text style.</summary>
    public static readonly TextStyle SubtitleStyle = TextRole.Footnote;

    /// <summary>The badge's text style.</summary>
    public static readonly TextStyle BadgeStyle = new(TextRole.Caption, FontWeight.Semibold);

    /// <summary>The stats grid's text style, labels and values alike.</summary>
    public static readonly TextStyle StatStyle = TextRole.Footnote;

    /// <summary>The description's text style.</summary>
    public static readonly TextStyle DescriptionStyle = TextRole.Footnote;

    /// <summary>The footer's text style.</summary>
    public static readonly TextStyle FooterStyle = TextRole.Caption;

    private GameTooltipLayout(Vector2 size, Rect icon, Rect title, Rect badge, Rect subtitle, float hairline, Rect stats, float statRowHeight, Rect description, Rect footer)
    {
        Size = size;
        Icon = icon;
        Title = title;
        Badge = badge;
        Subtitle = subtitle;
        Hairline = hairline;
        Stats = stats;
        StatRowHeight = statRowHeight;
        Description = description;
        Footer = footer;
    }

    /// <summary>The content's size.</summary>
    public Vector2 Size { get; }

    /// <summary>The icon's square; empty without an icon.</summary>
    public Rect Icon { get; }

    /// <summary>The title's box, wrapped to its lines; empty without a title.</summary>
    public Rect Title { get; }

    /// <summary>The badge's capsule; empty without a badge.</summary>
    public Rect Badge { get; }

    /// <summary>The subtitle's box under the title; empty without a subtitle.</summary>
    public Rect Subtitle { get; }

    /// <summary>The height of the hairline under the header, or NaN when there is none.</summary>
    public float Hairline { get; }

    /// <summary>The stats grid's box: rows of <see cref="StatRowHeight"/>, labels at its left edge and values at its right; empty without stats.</summary>
    public Rect Stats { get; }

    /// <summary>The height of one stats row, the gap under it included except after the last.</summary>
    public float StatRowHeight { get; }

    /// <summary>The description's box; empty without a description.</summary>
    public Rect Description { get; }

    /// <summary>The footer's box; empty without a footer.</summary>
    public Rect Footer { get; }

    /// <summary>Lays <paramref name="content"/> out with the tokens of <paramref name="look"/>, measuring text with <paramref name="measure"/>.</summary>
    public static GameTooltipLayout Compute<TMeasure>(in GameTooltipContent content, Look look, ref TMeasure measure)
        where TMeasure : struct, ITooltipMeasure
    {
        ArgumentNullException.ThrowIfNull(look);
        var maxWidth = MathF.Max(look.TooltipMaxWidth, 1f);
        var gap = look.SpaceSmall;
        var tight = look.SpaceExtraSmall;
        var iconSize = content.Icon != 0 ? look.ControlHeightLarge : 0f;
        var badgeSize = BadgeSize(content.Badge, look, ref measure);
        var lead = iconSize > 0f ? iconSize + gap : 0f;
        var trail = badgeSize.X > 0f ? badgeSize.X + gap : 0f;
        var stats = content.Stats.Span;
        var statColumns = StatColumns(stats, ref measure);
        var statWidth = stats.IsEmpty ? 0f : statColumns.X + look.SpaceLarge + statColumns.Y;
        var headerText = MathF.Max(Natural(content.Title, TitleStyle, ref measure), Natural(content.Subtitle, SubtitleStyle, ref measure));
        var header = lead + headerText + trail;
        var body = MathF.Max(Wrapped(content.Description, DescriptionStyle, maxWidth, 0, ref measure).X, Wrapped(content.Footer, FooterStyle, maxWidth, 0, ref measure).X);
        var widest = MathF.Max(MathF.Max(header, statWidth), body);
        var width = MathF.Min(maxWidth, MathF.Max(widest, iconSize));

        var column = MathF.Max(1f, width - lead - trail);
        var titleSize = Wrapped(content.Title, TitleStyle, column, HeaderMaxLines, ref measure);
        var subtitleSize = Wrapped(content.Subtitle, SubtitleStyle, column, HeaderMaxLines, ref measure);
        var titleRect = Box(new Vector2(lead, 0f), titleSize);
        var subtitleTop = titleSize.Y > 0f ? titleSize.Y + tight : 0f;
        var subtitleRect = Box(new Vector2(lead, subtitleTop), subtitleSize);
        var textHeight = subtitleSize.Y > 0f ? subtitleTop + subtitleSize.Y : titleSize.Y;
        var headerHeight = MathF.Max(MathF.Max(iconSize, badgeSize.Y), textHeight);
        var iconRect = Box(Vector2.Zero, new Vector2(iconSize, iconSize));
        var badgeRect = Box(new Vector2(width - badgeSize.X, 0f), badgeSize);

        var rowHeight = measure.LineHeight(StatStyle);
        var statsSize = stats.IsEmpty ? Vector2.Zero : new Vector2(width, stats.Length * rowHeight + (stats.Length - 1) * tight);
        var descriptionSize = Wrapped(content.Description, DescriptionStyle, width, 0, ref measure);
        var footerSize = Wrapped(content.Footer, FooterStyle, width, 0, ref measure);
        var hasBody = statsSize.Y > 0f || descriptionSize.Y > 0f || footerSize.Y > 0f;
        var y = headerHeight;
        var hairline = float.NaN;
        if (headerHeight > 0f && hasBody)
        {
            hairline = y + gap;
            y = hairline + gap;
        }

        var placed = false;
        var statsRect = Place(statsSize, width, gap, ref y, ref placed);
        var descriptionRect = Place(descriptionSize, width, gap, ref y, ref placed);
        var footerRect = Place(footerSize, width, gap, ref y, ref placed);
        return new GameTooltipLayout(new Vector2(width, y), iconRect, titleRect, badgeRect, subtitleRect, hairline, statsRect, rowHeight + tight, descriptionRect, footerRect);
    }

    /// <summary>The badge's capsule size for <paramref name="badge"/>: the badge text's line plus a tight space above and below, and a small space either side of the text, never narrower than tall.</summary>
    public static Vector2 BadgeSize<TMeasure>(string? badge, Look look, ref TMeasure measure)
        where TMeasure : struct, ITooltipMeasure
    {
        if (string.IsNullOrEmpty(badge))
        {
            return Vector2.Zero;
        }

        var height = measure.LineHeight(BadgeStyle) + look.SpaceExtraSmall * 2f;
        var width = measure.Measure(badge, BadgeStyle, 0f, 0).X + look.SpaceSmall * 2f;
        return new Vector2(MathF.Max(height, width), height);
    }

    private static Vector2 StatColumns<TMeasure>(ReadOnlySpan<GameTooltipStat> stats, ref TMeasure measure)
        where TMeasure : struct, ITooltipMeasure
    {
        var labels = 0f;
        var values = 0f;
        for (var index = 0; index < stats.Length; index++)
        {
            labels = MathF.Max(labels, Natural(stats[index].Label, StatStyle, ref measure));
            values = MathF.Max(values, Natural(stats[index].Value, StatStyle, ref measure));
        }

        return new Vector2(labels, values);
    }

    private static float Natural<TMeasure>(string? text, TextStyle style, ref TMeasure measure)
        where TMeasure : struct, ITooltipMeasure =>
        string.IsNullOrEmpty(text) ? 0f : measure.Measure(text, style, 0f, 0).X;

    private static Vector2 Wrapped<TMeasure>(string? text, TextStyle style, float width, int maxLines, ref TMeasure measure)
        where TMeasure : struct, ITooltipMeasure =>
        string.IsNullOrEmpty(text) ? Vector2.Zero : measure.Measure(text, style, width, maxLines);

    private static Rect Box(Vector2 position, Vector2 size) => size.X > 0f && size.Y > 0f ? Rect.FromSize(position, size) : default;

    private static Rect Place(Vector2 size, float width, float gap, ref float y, ref bool placed)
    {
        if (size.Y <= 0f)
        {
            return default;
        }

        if (placed)
        {
            y += gap;
        }

        var rect = Rect.FromSize(new Vector2(0f, y), new Vector2(width, size.Y));
        y += size.Y;
        placed = true;
        return rect;
    }
}

using System;
using System.Numerics;
using Glasswork.Layout;
using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>
/// Banners that drop in from the top of a surface and leave on their own. The center is a ring of <c>capacity</c>
/// banners over one char arena, so <see cref="Post"/> allocates nothing once the center is built; a post past the
/// capacity evicts the oldest banner. <see cref="Draw"/> goes last in the frame so the banners paint over the rest of
/// the surface: the newest on top, each sliding down and fading in and rising and fading out, dismissed by a tap, by a
/// sideways drag past <see cref="DismissFraction"/> of its width, or by its timer, which pauses while the pointer rests
/// on it. A banner is a pressable hit area that springs into place when its neighbours leave, holding the card that
/// carries the material, the shadow and the drag.
/// </summary>
public sealed class NotificationCenter
{
    /// <summary>The characters a banner holds for its icon, title and body together, in that order; what does not fit is cut.</summary>
    public const int SlotChars = 256;

    /// <summary>The fraction of its width a banner must be dragged past for a release to dismiss it; a shorter drag springs back.</summary>
    public const float DismissFraction = 0.4f;

    private const int DefaultCapacity = 8;
    private const float DefaultSeconds = 4f;
    private const int TitleLines = 1;
    private const int BodyLines = 2;

    // Font Awesome 5 Free solid, the face the Icon role draws with: info-circle, check-circle, exclamation-triangle, times-circle.
    private const string InfoGlyph = "";
    private const string SuccessGlyph = "";
    private const string WarningGlyph = "";
    private const string ErrorGlyph = "";

    private readonly Banner[] banners;
    private readonly char[] chars;
    private int head;
    private int count;
    private int nextSequence;

    /// <summary>A center holding up to <paramref name="capacity"/> banners at once; posting into a full center drops the oldest.</summary>
    public NotificationCenter(int capacity = DefaultCapacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "The center needs room for at least one banner.");
        }

        banners = new Banner[capacity];
        chars = new char[capacity * SlotChars];
    }

    /// <summary>The banners held, drawn or waiting.</summary>
    public int Count => count;

    /// <summary>Posts a banner that stays <paramref name="seconds"/> (forever when positive infinity) with the kind's glyph unless <paramref name="icon"/> gives one. The texts are copied into the banner's slot and cut at <see cref="SlotChars"/>.</summary>
    public void Post(ReadOnlySpan<char> title, ReadOnlySpan<char> body = default, NotificationKind kind = NotificationKind.Info, float seconds = DefaultSeconds, ReadOnlySpan<char> icon = default)
    {
        if (count == banners.Length)
        {
            head = Wrap(head + 1);
            count--;
        }

        var slot = Wrap(head + count);
        count++;
        var arena = chars.AsSpan(slot * SlotChars, SlotChars);
        var iconLength = Copy(icon, arena, 0);
        var titleLength = Copy(title, arena, iconLength);
        var bodyLength = Copy(body, arena, iconLength + titleLength);
        banners[slot] = new Banner
        {
            Sequence = nextSequence++,
            Kind = kind,
            SecondsLeft = seconds,
            IconLength = iconLength,
            TitleLength = titleLength,
            BodyLength = bodyLength,
        };
    }

    /// <summary>Removes the banner at <paramref name="index"/>, counted from the oldest held; it leaves with its exit transition on the next <see cref="Draw"/>.</summary>
    public void Dismiss(int index)
    {
        if ((uint)index >= (uint)count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "The index must be below Count.");
        }

        banners[Wrap(head + index)].Dismissed = true;
        RemoveDismissed();
    }

    /// <summary>Removes every banner.</summary>
    public void Clear()
    {
        count = 0;
    }

    /// <summary>Declares the banners; call it last in the frame. Up to <see cref="NotificationStyle.MaxVisible"/> of them stack from the top, newest first, under the surface's top edge with <see cref="Look.SpaceLarge"/> margins; nothing is declared while the center is empty, so it never blocks the pointer.</summary>
    public void Draw(Surface surface, in NotificationStyle style = default)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (count == 0)
        {
            return;
        }

        var look = surface.Look;
        var material = style.Material ?? look.PanelMaterial;
        var maxVisible = style.MaxVisible;
        using (surface.Box(StackStyle(look)))
        {
            var shown = 0;
            for (var ordinal = count - 1; ordinal >= 0; ordinal--)
            {
                var slot = Wrap(head + ordinal);
                if (shown < maxVisible)
                {
                    DrawBanner(surface, look, in material, slot);
                    shown++;
                    continue;
                }

                Tick(ref banners[slot], surface.DeltaSeconds);
            }
        }

        RemoveDismissed();
    }

    private void DrawBanner(Surface surface, Look look, in MaterialSpec material, int slot)
    {
        ref var banner = ref banners[slot];
        var arena = chars.AsSpan(slot * SlotChars, SlotChars);
        using (surface.Key(banner.Sequence))
        using (var scope = surface.Pressable(HitStyle(look), out var state))
        {
            Interact(surface, look, ref banner, in state, surface.LastRect(surface.KeyOf(scope)).Width / surface.Scale);
            using (surface.Row(CardStyle(look, in material, banner.Offset.Current)))
            {
                var icon = banner.IconLength > 0 ? arena[..banner.IconLength] : GlyphOf(banner.Kind);
                surface.Icon(icon, look.Type.Size(TextRole.Title), TintOf(look, banner.Kind));
                using (surface.Column(TextColumnStyle(look)))
                {
                    surface.Text(arena.Slice(banner.IconLength, banner.TitleLength), TextRole.Headline, look.Label, TextAlign.Start, TitleLines);
                    if (banner.BodyLength > 0)
                    {
                        surface.Text(arena.Slice(banner.IconLength + banner.TitleLength, banner.BodyLength), TextRole.Subheadline, look.SecondaryLabel, TextAlign.Start, BodyLines);
                    }
                }
            }
        }
    }

    private static void Interact(Surface surface, Look look, ref Banner banner, in NodeState state, float width)
    {
        if (state.Clicked)
        {
            banner.Dismissed = true;
            return;
        }

        if (state.Pressed)
        {
            banner.Held = true;
            banner.Offset.Snap(banner.Offset.Current + state.DragDelta.X / surface.Scale);
        }
        else if (banner.Held)
        {
            banner.Held = false;
            if (MathF.Abs(banner.Offset.Current) >= DismissFraction * width)
            {
                banner.Dismissed = true;
                return;
            }

            banner.Offset.Retarget(0f, look.Spring);
        }

        if (!banner.Held)
        {
            SpringBack(ref banner, look, surface.DeltaSeconds);
        }

        if (!state.Hovered && !state.Pressed)
        {
            Tick(ref banner, surface.DeltaSeconds);
        }
    }

    private static void SpringBack(ref Banner banner, Look look, float deltaSeconds)
    {
        if (look.ReduceMotion)
        {
            banner.Offset.Snap(0f);
            return;
        }

        banner.Offset.Advance(deltaSeconds);
    }

    private static void Tick(ref Banner banner, float deltaSeconds)
    {
        banner.SecondsLeft -= deltaSeconds;
        if (banner.SecondsLeft <= 0f)
        {
            banner.Dismissed = true;
        }
    }

    private void RemoveDismissed()
    {
        var kept = 0;
        for (var ordinal = 0; ordinal < count; ordinal++)
        {
            var from = Wrap(head + ordinal);
            if (banners[from].Dismissed)
            {
                continue;
            }

            var to = Wrap(head + kept);
            if (to != from)
            {
                banners[to] = banners[from];
                chars.AsSpan(from * SlotChars, SlotChars).CopyTo(chars.AsSpan(to * SlotChars, SlotChars));
            }

            kept++;
        }

        count = kept;
    }

    private int Wrap(int position) => position % banners.Length;

    private static int Copy(ReadOnlySpan<char> text, Span<char> arena, int start)
    {
        var length = Math.Min(text.Length, arena.Length - start);
        if (length > 0 && length < text.Length && char.IsHighSurrogate(text[length - 1]))
        {
            length--;
        }

        text[..length].CopyTo(arena[start..]);
        return length;
    }

    private static ReadOnlySpan<char> GlyphOf(NotificationKind kind) => kind switch
    {
        NotificationKind.Success => SuccessGlyph,
        NotificationKind.Warning => WarningGlyph,
        NotificationKind.Error => ErrorGlyph,
        _ => InfoGlyph,
    };

    private static Color TintOf(Look look, NotificationKind kind) => kind switch
    {
        NotificationKind.Success => look.Success,
        NotificationKind.Warning => look.Warning,
        NotificationKind.Error => look.Destructive,
        _ => look.Info,
    };

    private static BoxStyle StackStyle(Look look)
    {
        var layout = LayoutStyle.Default;
        layout.Absolute = true;
        layout.Anchor = Anchor.Top;
        layout.Width = Dimension.Fill();
        layout.Padding = Insets.Symmetric(look.SpaceLarge, 0f);
        layout.Offset = new Vector2(0f, look.SpaceLarge);
        layout.Spacing = look.SpaceSmall;
        var style = default(BoxStyle);
        style.Layout = layout;
        return style;
    }

    private static BoxStyle HitStyle(Look look)
    {
        var style = default(BoxStyle);
        style.Transition = TransitionKind.SlideDown | TransitionKind.Fade;
        style.Animate = look.Spring;
        return style;
    }

    private static BoxStyle CardStyle(Look look, in MaterialSpec material, float offset)
    {
        var layout = LayoutStyle.Default;
        layout.Axis = Axis.Horizontal;
        layout.Align = Align.Center;
        layout.Spacing = look.SpaceMedium;
        layout.Padding = Insets.All(look.SpaceMedium);
        layout.Offset = new Vector2(offset, 0f);
        var style = default(BoxStyle);
        style.Layout = layout;
        style.Background = material;
        style.Radius = Corners.All(look.RadiusLarge);
        style.Shadow = look.ShadowColor;
        style.ShadowBlur = look.SpaceMedium;
        style.ShadowOffset = new Vector2(0f, look.SpaceExtraSmall * 0.5f);
        return style;
    }

    private static BoxStyle TextColumnStyle(Look look)
    {
        var layout = LayoutStyle.Default;
        layout.Width = Dimension.Fill();
        layout.Spacing = look.SpaceExtraSmall;
        var style = default(BoxStyle);
        style.Layout = layout;
        return style;
    }

    private struct Banner
    {
        public int Sequence;
        public NotificationKind Kind;
        public float SecondsLeft;
        public int IconLength;
        public int TitleLength;
        public int BodyLength;
        public bool Dismissed;
        public bool Held;
        public SpringValue Offset;
    }
}

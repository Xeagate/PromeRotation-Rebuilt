using System;
using System.Numerics;
using System.Text;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend.Surfaces;
using Glasswork.Layout;
using Glasswork.Surfaces;

namespace Glasswork.Backend.Components;

/// <summary>
/// A message composer declared into a surface: a row on <see cref="Look.BarMaterial"/> holding an attach button, a draft
/// area in a <see cref="Look.TertiaryBackground"/> capsule that grows from one line to <see cref="MaxLines"/> with the
/// text, and a send button in the accent, enabled while the draft holds anything but white space. The buttons are
/// <see cref="Gw.IconButton"/>s and the area a borderless <see cref="Gw.TextArea"/>, each embedded through
/// <see cref="SurfaceHost.Embed"/>, so typing is ImGui's own.
/// <para>
/// Enter sends and Shift+Enter breaks the line, decided in ImGui's character filter callback: it sees the newline the
/// Enter key would insert, keeps it while Shift is held (and whenever no Enter key was pressed, so a pasted newline
/// stays), and otherwise asks the always callback that runs later in the same frame to copy the draft out of ImGui's
/// buffer and clear it. The area keeps its focus with an empty draft and the key never becomes a stray newline. A send
/// from the button clears the draft after the click deactivated the area, so ImGui reads the empty text when it is
/// focused again.
/// </para>
/// <para>
/// An embedded widget paints in its place in the surface's order, so an overlay covers it, and
/// <see cref="SurfaceHost"/> keeps the pointer from it wherever a node declared after it covers it, so a sheet or a
/// popover over the composer takes its own clicks. <c>interactive: false</c> keeps the bar's layout with surface-drawn
/// stand-ins for the buttons and the draft instead of live widgets.
/// </para>
/// </summary>
public sealed class Composer
{
    /// <summary>The attach button's glyph: FontAwesome's paperclip (U+F0C6), the face the Dalamud host binds to <see cref="TextRole.Icon"/>.</summary>
    public const string AttachGlyph = "";

    /// <summary>The send button's glyph: FontAwesome's paper-plane (U+F1D8).</summary>
    public const string SendGlyph = "";

    /// <summary>How many lines the area grows to unless <see cref="MaxLines"/> says otherwise.</summary>
    public const int DefaultMaxLines = 5;

    /// <summary>The most characters a draft holds.</summary>
    public const int MaxLength = 2048;

    // The dimming the widgets apply to a disabled control, for the send button's stand-in while an overlay covers it.
    private const float DisabledStandInAlpha = 0.45f;

    private static readonly ImGui.ImGuiInputTextCallbackDelegate InputCallback = OnInput;
    private static bool submitRequested;
    private static bool submitted;
    private static string submittedText = string.Empty;

    private string text = string.Empty;
    private int maxLines = DefaultMaxLines;
    private float areaHeight;

    /// <summary>The draft; never null. Setting it while the area is being edited takes effect once the area is focused again, as ImGui reads a buffer on activation.</summary>
    public string Text
    {
        get => text;
        set => text = value ?? string.Empty;
    }

    /// <summary>The most lines the area grows to before it scrolls; at least one, <see cref="DefaultMaxLines"/> by default.</summary>
    public int MaxLines
    {
        get => maxLines;
        set => maxLines = Math.Max(1, value);
    }

    /// <summary>The draft the last <see cref="ComposerAction.Send"/> delivered, trimmed of surrounding white space; empty until the first send.</summary>
    public string Sent { get; private set; } = string.Empty;

    /// <summary>True while the draft holds anything but white space, which is when the send button is enabled.</summary>
    public bool HasContent => ComponentLayout.HasContent(text);

    /// <summary>
    /// Declares the bar and returns what happened this frame: <see cref="ComposerAction.Send"/> once the draft was
    /// taken into <see cref="Sent"/> and <see cref="Text"/> cleared, <see cref="ComposerAction.Attach"/> when the
    /// attach button (shown while <paramref name="allowAttach"/>) was clicked, else <see cref="ComposerAction.None"/>.
    /// </summary>
    public ComposerAction Draw(SurfaceHost host, ImU8String hint, bool allowAttach = true, bool interactive = true)
    {
        ArgumentNullException.ThrowIfNull(host);
        var surface = host.Surface;
        var look = surface.Look;
        var action = ComposerAction.None;
        var buttonSize = new Vector2(look.ControlHeight, MathF.Max(look.ControlHeight, look.MinHit));
        using (var bar = surface.Row(BarStyle(look)))
        {
            var barWidth = ComponentLayout.KnownWidth(surface.LastRect(surface.KeyOf(bar)).Width / surface.Scale, surface.Size.X / surface.Scale);
            if (allowAttach && DrawAttach(host, look, buttonSize, interactive))
            {
                action = ComposerAction.Attach;
            }

            var fieldWidth = ComponentLayout.ComposerFieldWidth(barWidth, look.SpaceSmall, look.SpaceSmall, look.ControlHeight, allowAttach);
            if (DrawField(host, look, hint, fieldWidth, interactive))
            {
                action = ComposerAction.Send;
            }

            if (DrawSend(host, look, buttonSize, interactive))
            {
                Sent = text.Trim();
                action = ComposerAction.Send;
            }
        }

        if (action == ComposerAction.Send)
        {
            text = string.Empty;
        }

        return action;
    }

    private static bool DrawAttach(SurfaceHost host, Look look, Vector2 size, bool interactive)
    {
        if (!interactive)
        {
            DrawButtonStandIn(host.Surface, look, size, AttachGlyph, Color.Transparent, look.Accent);
            return false;
        }

        var slot = host.Embed(size);
        return !slot.IsEmpty && Gw.IconButton(AttachGlyph, ButtonStyle.Plain, ButtonSize.Regular, GwStrings.AttachUtf8);
    }

    private bool DrawSend(SurfaceHost host, Look look, Vector2 size, bool interactive)
    {
        var enabled = HasContent;
        if (!interactive)
        {
            var fill = enabled ? look.Accent : look.Accent.MultiplyAlpha(DisabledStandInAlpha);
            var ink = enabled ? look.OnAccent : look.OnAccent.MultiplyAlpha(DisabledStandInAlpha);
            DrawButtonStandIn(host.Surface, look, size, SendGlyph, fill, ink);
            return false;
        }

        var slot = host.Embed(size);
        if (slot.IsEmpty)
        {
            return false;
        }

        if (!enabled)
        {
            ImGui.BeginDisabled();
        }

        var clicked = Gw.IconButton(SendGlyph, ButtonStyle.Prominent, ButtonSize.Regular, GwStrings.SendUtf8);
        if (!enabled)
        {
            ImGui.EndDisabled();
        }

        return clicked && enabled;
    }

    private bool DrawField(SurfaceHost host, Look look, ImU8String hint, float fieldWidth, bool interactive)
    {
        var surface = host.Surface;
        var size = new Vector2(fieldWidth, areaHeight > 0f ? areaHeight : look.ControlHeight);
        using (surface.Box(CapsuleStyle(look)))
        {
            if (!interactive)
            {
                DrawDraftStandIn(surface, look, hint, size);
                return false;
            }

            var field = host.Embed(size);
            if (field.IsEmpty)
            {
                hint.Recycle();
                return false;
            }

            submitted = false;
            submitRequested = false;
            Gw.TextArea(ref text, hint, ComponentLayout.ComposerLines(text, maxLines), MaxLength, false, ImGuiInputTextFlags.CallbackCharFilter | ImGuiInputTextFlags.CallbackAlways, InputCallback, true);
            areaHeight = ImGui.GetItemRectSize().Y / Frame.Scale;
            if (!submitted)
            {
                return false;
            }

            submitted = false;
            if (!ComponentLayout.HasContent(submittedText))
            {
                return false;
            }

            Sent = submittedText.Trim();
            return true;
        }
    }

    private void DrawDraftStandIn(Surface surface, Look look, ImU8String hint, Vector2 size)
    {
        Span<char> stack = stackalloc char[ContentChars.StackLength];
        using var hintChars = new ContentChars(hint.Span, stack);
        hint.Recycle();
        var style = default(BoxStyle);
        style.Width = size.X;
        style.Height = size.Y;
        style.Padding = Insets.Symmetric(look.SpaceMedium, look.SpaceSmall);
        style.Clip = true;
        using (surface.Box(style))
        {
            if (text.Length == 0)
            {
                surface.Text(hintChars.Span, TextRole.Body, look.TertiaryLabel, TextAlign.Start, 1);
                return;
            }

            surface.Text(text, TextRole.Body, look.Label, TextAlign.Start, maxLines);
        }
    }

    private static void DrawButtonStandIn(Surface surface, Look look, Vector2 size, ReadOnlySpan<char> glyph, Color fill, Color ink)
    {
        var slot = default(BoxStyle);
        slot.Width = size.X;
        slot.Height = size.Y;
        slot.Justify = Justify.Center;
        slot.Align = Align.Center;
        var disc = default(BoxStyle);
        disc.Width = look.ControlHeight;
        disc.Height = look.ControlHeight;
        disc.Justify = Justify.Center;
        disc.Align = Align.Center;
        disc.Fill = fill;
        disc.Radius = Corners.All(look.ControlHeight * 0.5f);
        using (surface.Box(slot))
        using (surface.Box(disc))
        {
            surface.Icon(glyph, look.Type.ScaledSize(TextRole.Icon), ink);
        }
    }

    private static int OnInput(ref ImGuiInputTextCallbackData data)
    {
        if (data.EventFlag == ImGuiInputTextFlags.CallbackCharFilter)
        {
            if (data.EventChar != '\n' || !ComponentLayout.SubmitsOnEnter(EnterPressed(), ImGui.GetIO().KeyShift))
            {
                return 0;
            }

            submitRequested = true;
            return 1;
        }

        if (data.EventFlag != ImGuiInputTextFlags.CallbackAlways || !submitRequested)
        {
            return 0;
        }

        submitRequested = false;
        submittedText = Encoding.UTF8.GetString(data.BufTextSpan);
        data.DeleteChars(0, data.BufTextLen);
        submitted = true;
        return 0;
    }

    private static bool EnterPressed() => ImGui.IsKeyPressed(ImGuiKey.Enter, true) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter, true);

    private static BoxStyle BarStyle(Look look)
    {
        var style = default(BoxStyle);
        style.Axis = Axis.Horizontal;
        style.Align = Align.Center;
        style.Spacing = look.SpaceSmall;
        style.Padding = Insets.All(look.SpaceSmall);
        style.Width = Dimension.Fill();
        style.Background = look.BarMaterial;
        return style;
    }

    private static BoxStyle CapsuleStyle(Look look)
    {
        var style = default(BoxStyle);
        style.Width = Dimension.Fill();
        style.Fill = Accessible.Surface(look, look.TertiaryBackground);
        style.Radius = Corners.All(look.ControlHeight * 0.5f);
        style.Border = Accessible.Border(look);
        style.BorderWidth = Accessible.BorderThickness(look);
        return style;
    }
}

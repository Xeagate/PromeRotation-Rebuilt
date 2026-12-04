using System;

namespace Glasswork.Backend;

/// <summary>
/// The text the built-in widgets draw when the caller gives none, in English until a plugin sets it: the default
/// labels of <see cref="Gw.FormSubmit"/> and <see cref="Gw.Alert"/>, the coach mark's buttons and step counter, the
/// placeholders and empty lines of <c>Gw.ComboBox</c>, <see cref="Gw.IconPicker"/> and <see cref="LogView"/>, the keybind field's prompt, the composer's button tooltips,
/// and the defaults of a <see cref="CommandPalette"/>. Set them once, when the plugin starts or when the client's
/// language changes, on the framework thread (between frames is safe too): each set converts the text to UTF-8 once,
/// so drawing reads it without allocating. A label given to a call still wins over the table, and a palette's own
/// <see cref="CommandPalette.Placeholder"/>, <see cref="CommandPalette.NoMatches"/> and
/// <see cref="CommandPalette.RecentHeading"/> win over its defaults here. The table is the toolkit's, shared by every
/// window of the plugin, and deliberately not a <see cref="Look"/> token: a theme file carries no interface text.
/// </summary>
public static class GwStrings
{
    private static UiText submit = new("Submit");
    private static UiText confirm = new("OK");
    private static UiText cancel = new("Cancel");
    private static UiText back = new("Back");
    private static UiText next = new("Next");
    private static UiText done = new("Done");
    private static UiText skip = new("Skip");
    private static StepCount stepOfCount = StepCount.Parse("{0} of {1}");
    private static UiText search = new("Search");
    private static UiText noMatches = new("No matches");
    private static UiText searchIcons = new("Search icons");
    private static UiText pressAKey = new("Press a key");
    private static UiText filter = new("Filter");
    private static UiText noMatchingLines = new("No matching lines");
    private static UiText attach = new("Attach");
    private static UiText send = new("Send");
    private static UiText searchCommands = new("Search commands");
    private static UiText noMatchingCommands = new("No matching commands");
    private static UiText recent = new("Recent");

    /// <summary><see cref="Gw.FormSubmit"/>'s label when the call gives none: "Submit".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string Submit
    {
        get => submit.Text;
        set => submit = new UiText(value);
    }

    /// <summary><see cref="Gw.Alert"/>'s confirm button when the call gives none: "OK".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string Confirm
    {
        get => confirm.Text;
        set => confirm = new UiText(value);
    }

    /// <summary><see cref="Gw.Alert"/>'s cancel button when the call gives none: "Cancel".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string Cancel
    {
        get => cancel.Text;
        set => cancel = new UiText(value);
    }

    /// <summary>The coach mark's button to the step before: "Back".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string Back
    {
        get => back.Text;
        set => back = new UiText(value);
    }

    /// <summary>The coach mark's button to the next step: "Next".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string Next
    {
        get => next.Text;
        set => next = new UiText(value);
    }

    /// <summary>The coach mark's button on the last step, which ends the tour: "Done".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string Done
    {
        get => done.Text;
        set => done = new UiText(value);
    }

    /// <summary>The coach mark's button that ends the tour early: "Skip".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string Skip
    {
        get => skip.Text;
        set => skip = new UiText(value);
    }

    /// <summary>
    /// The coach mark's step counter, with <c>{0}</c> where the step's number goes (from 1) and <c>{1}</c> where the
    /// number of steps goes, each exactly once and in either order: "{0} of {1}" draws "2 of 3", "{1} 中第 {0} 步" draws
    /// "3 中第 2 步". Any other text is drawn as it is; braces other than the two placeholders are not allowed.
    /// </summary>
    /// <exception cref="ArgumentException">The value set is null, or lacks <c>{0}</c> or <c>{1}</c>, holds either twice, or holds another brace.</exception>
    public static string StepOfCount
    {
        get => stepOfCount.Pattern;
        set => stepOfCount = StepCount.Parse(value);
    }

    /// <summary>The placeholder of <c>Gw.ComboBox</c>'s filter field when the call gives none: "Search".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string Search
    {
        get => search.Text;
        set => search = new UiText(value);
    }

    /// <summary>The line a filtered <c>Gw.ComboBox</c> and the icon picker's grid show when nothing matches: "No matches".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string NoMatches
    {
        get => noMatches.Text;
        set => noMatches = new UiText(value);
    }

    /// <summary>The placeholder of <see cref="Gw.IconPicker"/>'s search field: "Search icons".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string SearchIcons
    {
        get => searchIcons.Text;
        set => searchIcons = new UiText(value);
    }

    /// <summary>What a keybind field shows while it waits for a key: "Press a key".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string PressAKey
    {
        get => pressAKey.Text;
        set => pressAKey = new UiText(value);
    }

    /// <summary>The placeholder of <see cref="LogView"/>'s filter field: "Filter".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string Filter
    {
        get => filter.Text;
        set => filter = new UiText(value);
    }

    /// <summary>The line <see cref="LogView"/> shows when its filter keeps no line: "No matching lines".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string NoMatchingLines
    {
        get => noMatchingLines.Text;
        set => noMatchingLines = new UiText(value);
    }

    /// <summary>The tooltip of the composer's attach button: "Attach".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string Attach
    {
        get => attach.Text;
        set => attach = new UiText(value);
    }

    /// <summary>The tooltip of the composer's send button: "Send".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string Send
    {
        get => send.Text;
        set => send = new UiText(value);
    }

    /// <summary>A <see cref="CommandPalette"/>'s search placeholder while it has none of its own: "Search commands".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string SearchCommands
    {
        get => searchCommands.Text;
        set => searchCommands = new UiText(value);
    }

    /// <summary>The line a <see cref="CommandPalette"/> shows when no command matches, while it has none of its own: "No matching commands".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string NoMatchingCommands
    {
        get => noMatchingCommands.Text;
        set => noMatchingCommands = new UiText(value);
    }

    /// <summary>The heading over a <see cref="CommandPalette"/>'s recently chosen commands, while it has none of its own: "Recent".</summary>
    /// <exception cref="ArgumentException">The value set is null or empty.</exception>
    public static string Recent
    {
        get => recent.Text;
        set => recent = new UiText(value);
    }

    internal static ReadOnlySpan<byte> SubmitUtf8 => submit.Utf8;

    internal static ReadOnlySpan<byte> ConfirmUtf8 => confirm.Utf8;

    internal static ReadOnlySpan<byte> CancelUtf8 => cancel.Utf8;

    internal static ReadOnlySpan<byte> SearchUtf8 => search.Utf8;

    internal static ReadOnlySpan<byte> SearchIconsUtf8 => searchIcons.Utf8;

    internal static ReadOnlySpan<byte> FilterUtf8 => filter.Utf8;

    internal static ReadOnlySpan<byte> AttachUtf8 => attach.Utf8;

    internal static ReadOnlySpan<byte> SendUtf8 => send.Utf8;

    internal static int FormatStepOfCount(int step, int count, Span<char> destination) => stepOfCount.Format(step, count, destination);
}

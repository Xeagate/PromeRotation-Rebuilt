using System;
using System.Diagnostics.CodeAnalysis;

namespace Glasswork;

public sealed partial class Look
{
    /// <summary>
    /// The Look as a theme: indented JSON in the schema 1 format of <c>docs/themes.md</c>, with every token written
    /// (colours as <c>#RRGGBB</c>, or <c>#RRGGBBAA</c> when not opaque), so <see cref="FromJson"/> reads it back to
    /// the same Look at eight bits per colour channel. A theme holds finite numbers only, as the reader accepts them.
    /// </summary>
    /// <exception cref="InvalidOperationException">A number token is NaN or infinite; the message names its path, as in <c>controls.tooltipMaxWidth: Infinity is not a finite number</c>.</exception>
    public string ToJson() => ThemeWriter.Write(this);

    /// <summary>
    /// Reads a theme: starts from the Look its <c>base</c> names (the dark Neutral Look when it names none) and applies
    /// only the keys present, so a theme can name a handful of tokens. A <c>base</c> this version does not know, as a
    /// family a later Glasswork added, starts from the Neutral Look of the theme's <c>isLight</c> appearance, so a theme
    /// written with every token, as <see cref="ToJson"/> writes one, still loads. Unknown keys are ignored; comments and
    /// trailing commas are allowed. Loading allocates; call it once, not per frame.
    /// </summary>
    /// <param name="json">The theme's text.</param>
    /// <returns>A new Look.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="json"/> is null.</exception>
    /// <exception cref="FormatException">The text is not JSON, a key holds the wrong type or a bad colour, a string or a key anywhere holds half of a surrogate pair (a lone <c>\uD800</c> to <c>\uDFFF</c> escape), or the schema is newer than this version reads; the message names the key's path, as in <c>colors.accent: expected #RRGGBB or #RRGGBBAA</c>.</exception>
    public static Look FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        return ThemeReader.Read(json);
    }

    /// <summary>Reads a theme as <see cref="FromJson"/> does, reporting a failure instead of throwing.</summary>
    /// <param name="json">The theme's text.</param>
    /// <param name="look">The Look read, or null on failure.</param>
    /// <param name="error">Null on success, or what was wrong, naming the key's path, as <see cref="FromJson"/>'s exception would.</param>
    /// <returns>True when the theme was read.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="json"/> is null.</exception>
    public static bool TryFromJson(string json, [NotNullWhen(true)] out Look? look, [NotNullWhen(false)] out string? error)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            look = ThemeReader.Read(json);
            error = null;
            return true;
        }
        catch (FormatException exception)
        {
            look = null;
            error = exception.Message;
            return false;
        }
    }

    internal float FocusRingThicknessSetting => focusRingThickness;
}

using System;

namespace Glasswork.Backend;

/// <summary>
/// The lines a <see cref="LogView"/> shows, read by index on the draw thread. Lines are appended at the end and keep
/// their index; a source that drops its lines reports a smaller <see cref="Count"/>, and the view starts over.
/// </summary>
public interface ILogSource
{
    /// <summary>How many lines the source holds now.</summary>
    int Count { get; }

    /// <summary>The level of the line at <paramref name="index"/>.</summary>
    LogLevel Level(int index);

    /// <summary>The text of the line at <paramref name="index"/>, without a trailing newline; long lines wrap.</summary>
    ReadOnlySpan<char> Text(int index);

    /// <summary>The time of the line at <paramref name="index"/> as it should read, or empty for none.</summary>
    ReadOnlySpan<char> Timestamp(int index);
}

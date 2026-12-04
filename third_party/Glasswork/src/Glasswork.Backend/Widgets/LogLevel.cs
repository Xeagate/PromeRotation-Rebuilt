namespace Glasswork.Backend;

/// <summary>How much a line of a <see cref="LogView"/> matters, from the chattiest to the most urgent.</summary>
public enum LogLevel
{
    /// <summary>Step by step detail, in the tertiary ink.</summary>
    Trace,

    /// <summary>Detail for whoever debugs the plugin, in the secondary ink.</summary>
    Debug,

    /// <summary>What the plugin is doing, in the label ink.</summary>
    Information,

    /// <summary>Something went wrong and the plugin carried on, in the Look's warning colour.</summary>
    Warning,

    /// <summary>Something failed, in the Look's destructive colour.</summary>
    Error,
}

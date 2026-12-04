namespace Glasswork.Components;

/// <summary>What a notification reports, which picks the banner's glyph and the colour it is tinted with.</summary>
public enum NotificationKind
{
    /// <summary>Neutral news, tinted <see cref="Look.Info"/>.</summary>
    Info = 0,

    /// <summary>Something succeeded, tinted <see cref="Look.Success"/>.</summary>
    Success = 1,

    /// <summary>Something needs attention, tinted <see cref="Look.Warning"/>.</summary>
    Warning = 2,

    /// <summary>Something failed, tinted <see cref="Look.Destructive"/>.</summary>
    Error = 3,
}

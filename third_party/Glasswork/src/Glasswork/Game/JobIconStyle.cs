namespace Glasswork.Game;

/// <summary>Which of the game's three icon sets <see cref="Jobs.IconId"/> picks for a class or job.</summary>
public enum JobIconStyle
{
    /// <summary>The bare emblem (icon 62000 plus the row id).</summary>
    Plain = 0,

    /// <summary>The emblem in its round frame, as the party list shows it (icon 62100 plus the row id).</summary>
    Framed = 1,

    /// <summary>The emblem as the gear set list shows it (icon 62800 plus the row id).</summary>
    Gearset = 2,
}

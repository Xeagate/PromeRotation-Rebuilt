namespace Glasswork.Game;

/// <summary>The game's own window themes, in the order its UI settings list them; <see cref="Look.FromGameTheme"/> picks the Look that matches each.</summary>
public enum GameTheme
{
    /// <summary>The default dark theme: the <see cref="Look.Eorzea"/> Look.</summary>
    Dark = 0,

    /// <summary>The light theme: the <see cref="Look.EorzeaLight"/> Look.</summary>
    Light = 1,

    /// <summary>The classic blue theme: the <see cref="Look.Classic"/> Look.</summary>
    Classic = 2,

    /// <summary>Clear Blue: the <see cref="Look.ClearBlue"/> Look.</summary>
    ClearBlue = 3,

    /// <summary>Clear White: the <see cref="Look.ClearGreyLight"/> Look.</summary>
    ClearWhite = 4,

    /// <summary>Clear Green: the <see cref="Look.ClearGreen"/> Look.</summary>
    ClearGreen = 5,

    /// <summary>Clear Grey: the <see cref="Look.ClearGrey"/> Look.</summary>
    ClearGrey = 6,

    /// <summary>Clear Pink: the <see cref="Look.ClearPinkLight"/> Look.</summary>
    ClearPink = 7,
}

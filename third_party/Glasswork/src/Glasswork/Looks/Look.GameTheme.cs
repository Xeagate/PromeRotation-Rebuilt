using Glasswork.Game;

namespace Glasswork;

public sealed partial class Look
{
    /// <summary>
    /// A fresh copy of the built-in Look that matches one of the game's window themes: Eorzea for Dark, Eorzea Light for
    /// Light, Classic, and the Clear Looks for the Clear themes (Clear White is the light Clear Grey Look, Clear Pink the
    /// light Clear Pink Look). A value outside the enum gives the Eorzea Look.
    /// </summary>
    public static Look FromGameTheme(GameTheme theme) => theme switch
    {
        GameTheme.Light => EorzeaLight(),
        GameTheme.Classic => Classic(),
        GameTheme.ClearBlue => ClearBlue(),
        GameTheme.ClearWhite => ClearGreyLight(),
        GameTheme.ClearGreen => ClearGreen(),
        GameTheme.ClearGrey => ClearGrey(),
        GameTheme.ClearPink => ClearPinkLight(),
        _ => Eorzea(),
    };
}

namespace Glasswork;

public sealed partial class Look
{
    private const float StatusContrast = 3f;

    // The Okabe-Ito colours the statuses move to, a deeper and a brighter take of each for light and dark Looks.
    private static readonly Color DeepBlue = Color.FromHex(0x0072B2);
    private static readonly Color SkyBlue = Color.FromHex(0x56B4E9);
    private static readonly Color Vermillion = Color.FromHex(0xD55E00);
    private static readonly Color BrightVermillion = Color.FromHex(0xF2853D);
    private static readonly Color Orange = Color.FromHex(0xE69F00);
    private static readonly Color Yellow = Color.FromHex(0xF0E442);
    private static readonly Color ReddishPurple = Color.FromHex(0xCC79A7);

    /// <summary>
    /// A copy for <paramref name="vision"/>: <see cref="ColorVision"/> set, and the status colours moved onto the
    /// Okabe-Ito palette so success, danger, warning and information stay apart. For protanopia and deuteranopia success
    /// turns blue, destructive vermillion, warning yellow and information reddish purple; for tritanopia success turns
    /// blue, warning orange and information reddish purple, and destructive keeps its red. The colours go through
    /// <see cref="WithStatusColors"/>, so each holds 3:1 and a switch on in the success colour follows it.
    /// <see cref="ColorVision.Typical"/> sets the token and leaves the colours as they are. The game kit reads the token
    /// too and gives roles and jobs hues that stay apart for that vision. Allocates a Look: call it when the setting
    /// changes, not per frame.
    /// </summary>
    public Look ForColorVision(ColorVision vision)
    {
        var look = Clone();
        look.ColorVision = vision;
        if (vision == ColorVision.Typical)
        {
            return look;
        }

        var success = IsLight ? DeepBlue : SkyBlue;
        if (vision == ColorVision.Tritanopia)
        {
            look.ApplyStatusColors(success, Orange, Destructive, ReddishPurple);
            return look;
        }

        look.ApplyStatusColors(success, Yellow, IsLight ? Vermillion : BrightVermillion, ReddishPurple);
        return look;
    }

    /// <summary>
    /// A copy with these status colours, each nudged in lightness, keeping its hue, until it holds 3:1 against
    /// <see cref="Background"/> and a card, as <see cref="WithAccent"/> nudges an accent; a switch that was on in the
    /// success colour follows the new one. Every other token is copied unchanged. Allocates a Look: call it when the
    /// colours change, not per frame.
    /// </summary>
    public Look WithStatusColors(Color success, Color warning, Color destructive, Color info)
    {
        var look = Clone();
        look.ApplyStatusColors(success, warning, destructive, info);
        return look;
    }

    private void ApplyStatusColors(Color success, Color warning, Color destructive, Color info)
    {
        var background = Background.WithAlpha(1f);
        var card = Color.Lerp(background, SecondaryBackground.WithAlpha(1f), SecondaryBackground.A);
        var readableSuccess = AccentNudge.Readable(success.WithAlpha(1f), 1f, StatusContrast, background, card);
        ToggleOn = ToggleOn == Success ? readableSuccess : ToggleOn;
        Success = readableSuccess;
        Warning = AccentNudge.Readable(warning.WithAlpha(1f), 1f, StatusContrast, background, card);
        Destructive = AccentNudge.Readable(destructive.WithAlpha(1f), 1f, StatusContrast, background, card);
        Info = AccentNudge.Readable(info.WithAlpha(1f), 1f, StatusContrast, background, card);
    }
}

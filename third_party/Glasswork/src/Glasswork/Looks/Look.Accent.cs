using System;

namespace Glasswork;

public sealed partial class Look
{
    private const float AccentContrast = 3f;
    private const float LinkContrast = 4.5f;

    /// <summary>
    /// A copy of the Look re-derived around a new accent. <see cref="Accent"/> and <see cref="ToggleOn"/> take the
    /// accent, <see cref="Link"/> takes it too, and <see cref="FocusRing"/> takes it at the ring's own opacity; each is
    /// nudged in lightness, in the Oklab space so its hue holds, only as far as it must go to reach 3:1 against
    /// <see cref="Background"/> and against a card (<see cref="SecondaryBackground"/> over the background), 4.5:1 for
    /// the link. A colour that already reads keeps its exact value; one that cannot read on both reads on the
    /// background alone. <see cref="OnAccent"/> becomes white or black, whichever reads better on the new accent. The
    /// accent's own opacity is ignored and every other token is copied unchanged. Allocates a Look; call it when the
    /// accent changes, not per frame.
    /// </summary>
    /// <param name="accent">The new accent; channels outside 0 to 1 are clamped.</param>
    /// <returns>A new Look.</returns>
    public Look WithAccent(Color accent)
    {
        var copy = Clone();
        var background = Background.WithAlpha(1f);
        var card = Color.Lerp(background, SecondaryBackground.WithAlpha(1f), Math.Clamp(SecondaryBackground.A, 0f, 1f));
        var opaque = new Color(Math.Clamp(accent.R, 0f, 1f), Math.Clamp(accent.G, 0f, 1f), Math.Clamp(accent.B, 0f, 1f));
        var ringAlpha = Math.Clamp(FocusRing.A, 0f, 1f);
        copy.Accent = AccentNudge.Readable(opaque, 1f, AccentContrast, background, card);
        copy.ToggleOn = copy.Accent;
        copy.Link = AccentNudge.Readable(opaque, 1f, LinkContrast, background, card);
        copy.FocusRing = AccentNudge.Readable(opaque, ringAlpha, AccentContrast, background, card).WithAlpha(ringAlpha);
        copy.OnAccent = Color.ContrastRatio(Color.White, copy.Accent) >= Color.ContrastRatio(Color.Black, copy.Accent) ? Color.White : Color.Black;
        return copy;
    }
}

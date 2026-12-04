namespace Glasswork.Themes;

/// <summary>
/// One contrast pair a Look's components rely on, as <see cref="LookAudit.Check"/> measured it: a token drawn over
/// the token it sits on, both named by their <see cref="Look"/> member names.
/// </summary>
/// <param name="Foreground">The token drawn on top, by its <see cref="Look"/> member name, such as <c>SecondaryLabel</c>.</param>
/// <param name="Background">The token it sits on, by its <see cref="Look"/> member name; <c>PanelMaterial</c> is the panel material's solid fill.</param>
/// <param name="Ratio">The contrast ratio, 1 to 21, of the foreground blended over the background against that background.</param>
/// <param name="Required">The least ratio the pair needs: 4.5 for text, 3 for tertiary text, controls and status colours.</param>
public readonly record struct ContrastCheck(string Foreground, string Background, float Ratio, float Required)
{
    /// <summary>True when <see cref="Ratio"/> reaches <see cref="Required"/>.</summary>
    public bool Passes => Ratio >= Required;
}

namespace Glasswork;

/// <summary>
/// Sizes, weights and faces per <see cref="TextRole"/>, in logical pixels at 1x UI scale. <see cref="TextScale"/> is
/// the user's text size setting: a pure multiplier applied when text is measured and drawn, never a rebuild.
/// </summary>
public sealed class TypeScale
{
    private const int RoleCount = 12;
    private const float DefaultLineHeightFactor = 1.25f;

    private readonly float[] sizes = new float[RoleCount];
    private readonly FontWeight[] weights = new FontWeight[RoleCount];
    private readonly TextRole[] faces = new TextRole[RoleCount];

    /// <summary>
    /// Creates the default scale: 30, 22, 19, 17, 16, 15, 14, 13, 11.5, 11, mono 14 and icon 16, bold large titles,
    /// semibold titles and headlines, every role in its own face.
    /// </summary>
    public TypeScale()
    {
        for (var roleIndex = 0; roleIndex < RoleCount; roleIndex++)
        {
            faces[roleIndex] = (TextRole)roleIndex;
        }

        Set(TextRole.LargeTitle, 30f, FontWeight.Bold);
        Set(TextRole.Title, 22f, FontWeight.Semibold);
        Set(TextRole.Title2, 19f, FontWeight.Semibold);
        Set(TextRole.Headline, 17f, FontWeight.Semibold);
        Set(TextRole.Body, 16f, FontWeight.Regular);
        Set(TextRole.Callout, 15f, FontWeight.Regular);
        Set(TextRole.Subheadline, 14f, FontWeight.Regular);
        Set(TextRole.Footnote, 13f, FontWeight.Regular);
        Set(TextRole.Caption, 11.5f, FontWeight.Regular);
        Set(TextRole.Caption2, 11f, FontWeight.Regular);
        Set(TextRole.Mono, 14f, FontWeight.Regular);
        Set(TextRole.Icon, 16f, FontWeight.Regular);
    }

    /// <summary>The user's text size multiplier; 1 is the designed size.</summary>
    public float TextScale { get; set; } = 1f;

    /// <summary>Line height as a multiple of the size.</summary>
    public float LineHeightFactor { get; set; } = DefaultLineHeightFactor;

    /// <summary>The role's size in logical pixels, before <see cref="TextScale"/>.</summary>
    public float Size(TextRole role) => sizes[(int)role];

    /// <summary>The role's size with <see cref="TextScale"/> applied.</summary>
    public float ScaledSize(TextRole role) => sizes[(int)role] * TextScale;

    /// <summary>The role's default weight.</summary>
    public FontWeight Weight(TextRole role) => weights[(int)role];

    /// <summary>The weight a style resolves to: its own, or its role's.</summary>
    public FontWeight Weight(TextStyle style) => style.Weight ?? weights[(int)style.Role];

    /// <summary>The line height for a role in logical pixels, with <see cref="TextScale"/> applied.</summary>
    public float LineHeight(TextRole role) => ScaledSize(role) * LineHeightFactor;

    /// <summary>
    /// The role whose face draws a role's text: the role itself unless <see cref="SetFace"/> sent it to another, as a
    /// Look whose labels read in the monospace face sends them to <see cref="TextRole.Mono"/>. The host's font source
    /// picks the face for the role this returns; the size, weight and line height stay the role's own.
    /// </summary>
    public TextRole Face(TextRole role) => faces[(int)role];

    /// <summary>Sets a role's size and weight.</summary>
    public void Set(TextRole role, float size, FontWeight weight)
    {
        sizes[(int)role] = size;
        weights[(int)role] = weight;
    }

    /// <summary>
    /// Draws a role's text in the face of <paramref name="face"/> at the role's own size, weight and line height;
    /// passing the role itself gives it back its own face. Measuring and drawing both read it, so text lays out in the
    /// face it paints in.
    /// </summary>
    public void SetFace(TextRole role, TextRole face) => faces[(int)role] = face;

    /// <summary>A copy with the same sizes, weights, faces and scale.</summary>
    public TypeScale Clone()
    {
        var copy = new TypeScale { TextScale = TextScale, LineHeightFactor = LineHeightFactor };
        for (var roleIndex = 0; roleIndex < RoleCount; roleIndex++)
        {
            copy.sizes[roleIndex] = sizes[roleIndex];
            copy.weights[roleIndex] = weights[roleIndex];
            copy.faces[roleIndex] = faces[roleIndex];
        }

        return copy;
    }
}

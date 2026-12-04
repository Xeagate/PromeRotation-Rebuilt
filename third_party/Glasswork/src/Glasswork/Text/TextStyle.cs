namespace Glasswork;

/// <summary>A text role with an optional weight override.</summary>
/// <param name="Role">The role, which sets the size and the default weight.</param>
/// <param name="Weight">A weight that replaces the role's default, or null for the default.</param>
public readonly record struct TextStyle(TextRole Role, FontWeight? Weight = null)
{
    /// <summary>The role's style at its default weight.</summary>
    public static implicit operator TextStyle(TextRole role) => new(role);

    /// <summary>The same role at another weight.</summary>
    public TextStyle With(FontWeight weight) => this with { Weight = weight };
}

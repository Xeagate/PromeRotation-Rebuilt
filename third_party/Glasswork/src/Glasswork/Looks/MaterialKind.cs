namespace Glasswork;

/// <summary>What a surface is made of. The backend draws glass kinds through the glass layer when one is present and a solid fill otherwise.</summary>
public enum MaterialKind
{
    /// <summary>Nothing is drawn behind the content.</summary>
    None = 0,

    /// <summary>An opaque or translucent fill from the Look.</summary>
    Solid = 1,

    /// <summary>Heavily diffused glass: content behind it is a wash of colour.</summary>
    Frosted = 2,

    /// <summary>The everyday glass: diffused body, refractive rim.</summary>
    Glass = 3,

    /// <summary>A nearly transparent lens over content.</summary>
    ClearGlass = 4,
}

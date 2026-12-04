namespace Glasswork.Backend.Preview;

/// <summary>What a <see cref="PreviewInput"/> does.</summary>
public enum PreviewInputKind
{
    /// <summary>Moves the pointer to the input's position, for a hover.</summary>
    Move,

    /// <summary>Moves the pointer to the input's position and presses the left button there.</summary>
    Press,

    /// <summary>Moves the pointer to the input's position and releases the left button there, ending a click or a drag.</summary>
    Release,

    /// <summary>Presses the input's key on its frame and releases it on the next.</summary>
    Key,

    /// <summary>Moves the pointer to the input's position and turns the wheel by the input's notches.</summary>
    Wheel,
}

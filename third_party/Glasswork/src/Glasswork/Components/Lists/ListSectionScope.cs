using System;
using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>
/// An open list section from <see cref="ListRows.BeginSection"/>: rows declared before it is disposed go inside the
/// card, and disposing it closes the card, declares the footer under it and closes the section. Declare it in a
/// <c>using</c> block like a <see cref="NodeScope"/>; it holds the footer text, so it lives on the stack.
/// </summary>
public readonly ref struct ListSectionScope : IDisposable
{
    private readonly Surface surface;
    private readonly NodeScope section;
    private readonly NodeScope card;
    private readonly ReadOnlySpan<char> footer;

    internal ListSectionScope(Surface surface, NodeScope section, NodeScope card, ReadOnlySpan<char> footer)
    {
        this.surface = surface;
        this.section = section;
        this.card = card;
        this.footer = footer;
    }

    /// <summary>The card node the rows are declared into this frame.</summary>
    public int Node => card.Node;

    /// <summary>Closes the card, declares the footer and closes the section; throws when a row scope is still open or the section was already closed.</summary>
    public void Dispose()
    {
        card.Dispose();
        ListRows.CloseSection(surface, footer);
        section.Dispose();
    }
}

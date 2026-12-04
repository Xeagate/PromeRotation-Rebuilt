using System;
using Glasswork.Layout;

namespace Glasswork.Surfaces;

/// <summary>
/// An open <see cref="Surface.Splitter"/>: the first pane is open when it is returned, <see cref="Next"/> moves to the
/// second, and disposing it closes the split. Declare it in a <c>using</c> block like a <see cref="NodeScope"/>.
/// </summary>
public readonly ref struct SplitterScope : IDisposable
{
    private readonly Surface surface;

    internal SplitterScope(Surface surface, int containerDepth, int paneDepth, ulong dividerKey, Axis axis, float secondShare, float highlight, string file, int line)
    {
        this.surface = surface;
        ContainerDepth = containerDepth;
        PaneDepth = paneDepth;
        DividerKey = dividerKey;
        Axis = axis;
        SecondShare = secondShare;
        Highlight = highlight;
        File = file;
        Line = line;
    }

    internal int ContainerDepth { get; }

    internal int PaneDepth { get; }

    internal ulong DividerKey { get; }

    internal Axis Axis { get; }

    internal float SecondShare { get; }

    internal float Highlight { get; }

    internal string File { get; }

    internal int Line { get; }

    /// <summary>Closes the first pane, declares the divider and opens the second pane; throws when called twice.</summary>
    public void Next() => surface.SplitNext(in this);

    /// <summary>Closes the second pane (declaring the divider and an empty second pane first when <see cref="Next"/> was never called) and the split.</summary>
    public void Dispose() => surface.EndSplitter(in this);
}

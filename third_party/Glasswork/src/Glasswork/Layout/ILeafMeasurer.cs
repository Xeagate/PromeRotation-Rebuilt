using System.Numerics;

namespace Glasswork.Layout;

/// <summary>Measures the leaves of a layout tree: text, icons, images and embedded items, whatever the host paints that the solver cannot size by itself.</summary>
public interface ILeafMeasurer
{
    /// <summary>The size in pixels the leaf wants for a pixel proposal: text wraps to a proposed width and reports the height it then needs; an unconstrained axis means the leaf may take what it likes there.</summary>
    Vector2 Measure(int node, in SizeProposal proposal);
}

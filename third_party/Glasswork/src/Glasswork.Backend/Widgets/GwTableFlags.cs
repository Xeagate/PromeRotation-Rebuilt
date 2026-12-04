using System;

namespace Glasswork.Backend;

/// <summary>How a <see cref="Gw.BeginTable"/> table behaves: which of ImGui's table features it keeps and what the Look adds.</summary>
[Flags]
public enum GwTableFlags
{
    /// <summary>A plain table: fixed column order, no sorting, no resizing, rows that grow the window.</summary>
    None = 0,

    /// <summary>Clicking a header sorts by its column; read the change with <see cref="Gw.TableSortChanged"/>.</summary>
    Sortable = 1,

    /// <summary>Dragging the edge between two headers resizes the columns.</summary>
    Resizable = 2,

    /// <summary>Dragging a header reorders the columns.</summary>
    Reorderable = 4,

    /// <summary>Right-clicking the header row opens ImGui's menu for hiding columns.</summary>
    Hideable = 8,

    /// <summary>Every other row takes a quiet fill.</summary>
    Zebra = 16,

    /// <summary>The body scrolls under a frozen header row; give the table a height to scroll in.</summary>
    ScrollY = 32,

    /// <summary>A click anywhere on a row reports it from <see cref="Gw.TableRow"/>, without taking clicks from controls in its cells.</summary>
    Selectable = 64,

    /// <summary>No separators between rows or under the header, and no panel material behind the table, for a table inside a card.</summary>
    Borderless = 128,
}

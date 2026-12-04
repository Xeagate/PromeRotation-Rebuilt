using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>Draws the content of a <see cref="Sheet"/>; a plugin's screen classes implement it so a frame allocates nothing.</summary>
public interface ISheetContent
{
    /// <summary>Declares the content into the column that fills the panel under the grabber; <paramref name="sheet"/> is there to change the detent or dismiss.</summary>
    void DrawSheet(Surface surface, Sheet sheet);
}

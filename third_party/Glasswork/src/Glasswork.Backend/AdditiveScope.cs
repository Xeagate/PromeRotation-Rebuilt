using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

/// <summary>
/// Additive light in a draw list for a using block, from <see cref="Paint.BeginAdditive"/>: while
/// <see cref="IsAdditive"/> is true, what is drawn adds its colour times its alpha to what is behind it; disposing the
/// scope restores the renderer's blend. When it is false nothing was recorded and drawing blends as usual, so pick the
/// colours for that path (<see cref="Glasswork.Effects.LightBlend.Alpha"/>).
/// </summary>
public ref struct AdditiveScope
{
    private readonly ImDrawListPtr drawList;
    private readonly GlassLayer? glass;
    private bool open;

    internal AdditiveScope(ImDrawListPtr drawList, GlassLayer? glass, bool open)
    {
        this.drawList = drawList;
        this.glass = glass;
        this.open = open;
    }

    /// <summary>True when the additive blend was recorded and is in force until the scope ends.</summary>
    public readonly bool IsAdditive => open;

    /// <summary>Ends the additive light, once; a second call does nothing.</summary>
    public void Dispose()
    {
        if (!open)
        {
            return;
        }

        open = false;
        glass?.EndAdditive(drawList);
    }
}

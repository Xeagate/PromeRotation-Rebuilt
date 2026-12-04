using System.Runtime.Loader;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend.Effects;

// Gw.BeginGlow's two channels come from a splitter of its own, not the draw list's built-in one, so a glow can wrap a
// card or a section (which split the draw list themselves) and sit inside one. The splitter lives as long as the
// plugin's copy of the library: it is freed when that collectible load context unloads, and left to the process
// otherwise, since ImGui's contexts may be gone by the time the default context unloads at exit.
internal static class GlowChannels
{
    public const int Count = 2;
    public const int Back = 0;
    public const int Front = 1;

    private static ImDrawListSplitterPtr splitter;

    public static void Split(ImDrawListPtr drawList)
    {
        if (splitter.IsNull)
        {
            splitter = ImGui.ImDrawListSplitter();
            FreeOnUnload();
        }

        splitter.Split(drawList, Count);
        splitter.SetCurrentChannel(drawList, Front);
    }

    public static void ToBack(ImDrawListPtr drawList) => splitter.SetCurrentChannel(drawList, Back);

    public static void Merge(ImDrawListPtr drawList) => splitter.Merge(drawList);

    // A glow left open by a frame that threw left the splitter holding buffers it shares with that frame's draw list,
    // so freeing or reusing them could free or append the draw list's own memory. The splitter is dropped instead
    // (a small leak on a path that only a throwing frame takes) and the next Split makes a fresh one.
    public static void Abandon() => splitter = default;

    private static void FreeOnUnload()
    {
        var context = AssemblyLoadContext.GetLoadContext(typeof(GlowChannels).Assembly);
        if (context is null || !context.IsCollectible)
        {
            return;
        }

        context.Unloading += static _ => Free();
    }

    private static void Free()
    {
        if (splitter.IsNull)
        {
            return;
        }

        splitter.Destroy();
        splitter = default;
    }
}

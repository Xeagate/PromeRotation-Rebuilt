using System;
using Glasswork.Effects;

namespace Glasswork.Backend.Effects;

internal static class AmbientLook
{
    // A few Looks at once: a frame can open the context again for a second window with a Look of its own, and a surface
    // can paint with yet another, so one slot would rebuild (and allocate) on every switch.
    private const int Slots = 4;

    private static readonly Entry[] Entries = new Entry[Slots];
    private static int nextSlot;

    public static Look? Current => Frame.IsOpen ? Frame.Look : null;

    // FromLook allocates its colours, so they are built again only when no slot holds the tokens they come from.
    public static ReadOnlyMemory<Color> Colors(Look look)
    {
        var key = new Tokens(look.Accent, look.Info, look.Background, look.IsLight);
        for (var slot = 0; slot < Slots; slot++)
        {
            ref readonly var entry = ref Entries[slot];
            if (entry.Built && entry.Key == key)
            {
                return entry.Colors;
            }
        }

        var built = MeshGradientSpec.FromLook(look).Colors;
        Entries[nextSlot] = new Entry(key, built, true);
        nextSlot = (nextSlot + 1) % Slots;
        return built;
    }

    private readonly record struct Tokens(Color Accent, Color Info, Color Background, bool IsLight);

    private readonly record struct Entry(Tokens Key, ReadOnlyMemory<Color> Colors, bool Built);
}

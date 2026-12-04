using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using Glasswork.Backend;

namespace Glasswork.Dalamud;

/// <summary>Overloads of the drop-in widgets that take Dalamud's own types.</summary>
public static class GwDalamud
{
    /// <summary>
    /// <see cref="Gw.KeybindField"/> over Dalamud's <see cref="VirtualKey"/>: the field shows and stores the key as its
    /// Win32 virtual-key code, and <see cref="VirtualKey.NO_KEY"/> is none. Returns true on the frame the key changed.
    /// </summary>
    public static bool KeybindField(ref VirtualKey key, ImU8String label = default)
    {
        var code = (int)key;
        var changed = Gw.KeybindField(ref code, label);
        if (changed)
        {
            key = (VirtualKey)code;
        }

        return changed;
    }
}

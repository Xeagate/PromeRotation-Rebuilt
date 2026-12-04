using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;
using Glasswork.Game;

namespace Glasswork.Dalamud;

/// <summary>
/// Game icons and game tooltips as <see cref="Gw"/> drop-ins, through the <see cref="GlassworkHost"/> whose
/// <see cref="GlassworkHost.BeginFrame"/> ran last: call them between <c>ImGui.Begin</c> and <c>ImGui.End</c> inside the
/// host's frame. Without a host they draw a placeholder and show no tooltip.
/// </summary>
public static class GwGame
{
    private const float BodyLines = 2f;
    private const float RadiusFraction = 0.2f;

    private static readonly GameTooltipContent Nothing = new();

    /// <summary>The host whose frame is open; set by <see cref="GlassworkHost.BeginFrame"/>.</summary>
    internal static GlassworkHost? Host { get; set; }

    /// <summary>
    /// Game icon <paramref name="iconId"/> as one item at the cursor, <paramref name="size"/> logical units square (0
    /// takes two Body lines), its corners rounded by the Look's small radius up to a fifth of the size; a placeholder in
    /// the secondary fill while it loads.
    /// </summary>
    public static void Icon(uint iconId, float size = 0f, bool highQuality = false)
    {
        var look = Frame.Look;
        var logical = size > 0f ? size : look.Type.LineHeight(TextRole.Body) * BodyLines;
        var texture = Host?.Icons.Get(iconId, highQuality) ?? 0;
        Gw.Image(texture, new Vector2(logical, logical), null, MathF.Min(look.RadiusSmall, logical * RadiusFraction));
    }

    /// <summary>The emblem of the class or job in ClassJob row <paramref name="classJobRowId"/>, in <paramref name="style"/>, as <see cref="Icon"/> draws it.</summary>
    public static void JobIcon(uint classJobRowId, float size = 0f, JobIconStyle style = JobIconStyle.Framed) =>
        Icon(Jobs.IconId(classJobRowId, style), size);

    /// <summary>The game tooltip of item <paramref name="itemId"/> for the last item, built the first time the pointer rests on it (<see cref="GameTooltips.Item"/>, <see cref="Gw.GameTooltip"/>).</summary>
    public static void ItemTooltip(uint itemId, bool highQuality = false)
    {
        var host = Host;
        if (host == null || !ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
        {
            Gw.GameTooltip(in Nothing);
            return;
        }

        Gw.GameTooltip(in host.Tooltips.Item(itemId, highQuality));
    }

    /// <summary>The game tooltip of action <paramref name="actionId"/> for the last item, built the first time the pointer rests on it (<see cref="GameTooltips.Action"/>, <see cref="Gw.GameTooltip"/>).</summary>
    public static void ActionTooltip(uint actionId)
    {
        var host = Host;
        if (host == null || !ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
        {
            Gw.GameTooltip(in Nothing);
            return;
        }

        Gw.GameTooltip(in host.Tooltips.Action(actionId));
    }
}

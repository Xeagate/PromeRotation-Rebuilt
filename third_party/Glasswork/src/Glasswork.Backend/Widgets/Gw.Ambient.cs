using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend.Effects;
using Glasswork.Effects;

namespace Glasswork.Backend;

public static partial class Gw
{
    private static GlowSpec openGlow;
    private static ImDrawListPtr glowDrawList;
    private static int glowFrame = -1;
    private static bool glowOpen;

    /// <summary>
    /// Fills the current window's body with a mesh gradient, behind its content: call it first in the window, right
    /// after <c>ImGui.Begin</c> (or <c>BeginChild</c>). The body is the window below its title bar, inside its border,
    /// with the window's own rounding on the corners it rounds, and stays inside whatever clips the window. The field
    /// moves on <see cref="Frame.Time"/>; see <see cref="Paint.MeshGradient"/> for the colours and the switches. Reserves
    /// no item and allocates nothing.
    /// </summary>
    /// <param name="spec">The field; empty colours take <see cref="MeshGradientSpec.FromLook"/>'s from the frame's Look.</param>
    /// <param name="opacity">Multiplies the field's alpha, for a softer wash over the window's own background.</param>
    public static void MeshBackground(in MeshGradientSpec spec, float opacity = 1f)
    {
        var window = ImGuiP.GetCurrentWindowRead();
        var drawList = ImGui.GetWindowDrawList();
        var position = ImGui.GetWindowPos();
        var border = window.WindowBorderSize;
        var titleBar = window.TitleBarHeight();
        var body = new Rect(new Vector2(position.X + border, position.Y + MathF.Max(titleBar, border)), position + ImGui.GetWindowSize() - new Vector2(border));
        ref var outer = ref window.OuterRectClipped;
        var clip = body.Intersect(new Rect(outer.Min, outer.Max));
        if (body.IsEmpty || clip.IsEmpty)
        {
            return;
        }

        var rounding = MathF.Max(0f, window.WindowRounding - border);
        var top = titleBar > 0f ? 0f : rounding;
        drawList.PushClipRect(clip.Min, clip.Max, false);
        Paint.MeshGradient(drawList, body, new Corners(top, top, rounding, rounding), CornerStyle.Circular, in spec, Frame.Time, opacity);
        drawList.PopClipRect();
    }

    /// <summary>
    /// Opens a glow behind everything drawn until <see cref="EndGlow"/>: an ImGui group, with the content in the front
    /// one of two draw list channels and the glow painted in the back one around the group's rect at
    /// <see cref="EndGlow"/>, with the Look's large radius (never past half the rect's short side) and corner curve. The
    /// channels are a splitter of the glow's own, so a glow may wrap a card or a section and sit inside one. A pulse
    /// moves on <see cref="Frame.Time"/>; see <see cref="Paint.Glow"/> for the colours and the switches.
    /// </summary>
    /// <param name="glow">The glow; its radius is in logical units.</param>
    /// <exception cref="InvalidOperationException">A glow is already open this frame: glows do not nest.</exception>
    public static void BeginGlow(in GlowSpec glow)
    {
        if (glowOpen)
        {
            if (glowFrame == Frame.FrameIndex)
            {
                throw new InvalidOperationException("Gw.BeginGlow does not nest: close the open glow with Gw.EndGlow before opening another.");
            }

            GlowChannels.Abandon();
        }

        var drawList = ImGui.GetWindowDrawList();
        GlowChannels.Split(drawList);
        openGlow = glow;
        glowDrawList = drawList;
        glowFrame = Frame.FrameIndex;
        glowOpen = true;
        ImGui.BeginGroup();
    }

    /// <summary>Closes the glow <see cref="BeginGlow"/> opened: ends the group, paints the glow behind it and merges the channels. The group stays the last item, so <c>ImGui.IsItemHovered</c> describes it.</summary>
    /// <exception cref="InvalidOperationException">No glow is open.</exception>
    public static void EndGlow()
    {
        if (!glowOpen)
        {
            throw new InvalidOperationException("Gw.EndGlow has no open Gw.BeginGlow to close.");
        }

        glowOpen = false;
        ImGui.EndGroup();
        var rect = new Rect(ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        var look = Frame.Look;
        var radius = MathF.Min(Px(look.RadiusLarge), MathF.Min(rect.Width, rect.Height) * 0.5f);
        GlowChannels.ToBack(glowDrawList);
        Paint.Glow(glowDrawList, rect, Corners.All(radius), look.CornerStyle, in openGlow, Frame.Scale, Frame.Time);
        GlowChannels.Merge(glowDrawList);
    }
}

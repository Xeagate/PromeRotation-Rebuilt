using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Xaiver.Dalamud;

internal static class XaiverWindowSurface
{
    internal const float NativeRadius = 24f;

    internal static bool ControlButton(string label, bool primary = false)
    {
        if (!Plugin.UsesNativeGlass)
            return ImGui.Button(label, new Vector2(-1, 36));

        var rounding = Math.Clamp(ImGui.GetStyle().WindowRounding * .5f, 4, 16);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, rounding);
        ImGui.PushStyleColor(ImGuiCol.Button, WithOpacity(ImGui.GetColorU32(primary ? ImGuiCol.HeaderActive : ImGuiCol.Button), .72f));
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, WithOpacity(ImGui.GetColorU32(ImGuiCol.ButtonHovered), .92f));
        try { return ImGui.Button(label, new Vector2(-1, 36)); }
        finally
        {
            ImGui.PopStyleColor(2);
            ImGui.PopStyleVar();
        }
    }

    // Child regions have their own palette tint and remain ordinary ImGui child windows.
    internal static bool BeginRegion(string id, Vector2 size, bool border, float nativeOpacity,
        uint? customBackground = null)
    {
        var translucent = Plugin.UsesNativeGlass;
        if (!translucent && customBackground is null) return ImGui.BeginChild(id, size, border);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, translucent
            ? WithOpacity(ImGui.GetColorU32(ImGuiCol.FrameBg), nativeOpacity)
            : customBackground.GetValueOrDefault());
        if (translucent)
            ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, Math.Clamp(ImGui.GetStyle().WindowRounding * .58f, 4, 18));
        try { return ImGui.BeginChild(id, size, border || translucent); }
        finally
        {
            if (translucent) ImGui.PopStyleVar();
            ImGui.PopStyleColor();
        }
    }

    internal static void ResourceBar(float value, string label)
    {
        if (!Plugin.UsesNativeGlass)
        {
            ImGui.ProgressBar(value, new Vector2(-1, 0), label);
            return;
        }

        ImGui.TextUnformatted(label);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 6);
        ImGui.PushStyleColor(ImGuiCol.FrameBg, WithOpacity(ImGui.GetColorU32(ImGuiCol.FrameBg), .54f));
        try { ImGui.ProgressBar(value, new Vector2(-1, 0), string.Empty); }
        finally
        {
            ImGui.PopStyleColor();
            ImGui.PopStyleVar();
        }
    }

    internal static void DrawGlass(XaiverAppearance appearance, float amount)
    {
        var look = appearance.Look;
        var scale = appearance.Scale;
        var start = ImGui.GetWindowPos();
        var size = ImGui.GetWindowSize();
        if (!float.IsFinite(size.X) || !float.IsFinite(size.Y) || size.X <= 2 || size.Y <= 2)
            return;

        var strength = float.IsFinite(amount) ? Math.Clamp(amount, 0, 1) : .75f;
        var fillOpacity = Plugin.UsesNativeGlass ? .69f + strength * .19f : .83f + strength * .13f;
        var amethyst = AppearanceCatalog.FamilyOf(look.Name) == AppearanceCatalog.Amethyst;
        var end = start + size;
        var radius = Math.Clamp(ImGui.GetStyle().WindowRounding, 0, MathF.Min(size.X, size.Y) * .5f);
        var draw = ImGui.GetWindowDrawList();
        // Draw into this window's normal content clip, leaving title bar and scroll bars alone.
        draw.AddRectFilled(start, end, look.Background.WithAlpha(fillOpacity).ToAbgr(), radius);
        var edge = look.Separator.WithAlpha(amethyst ? .82f : .43f).ToAbgr();
        DrawRim(start, end, edge, radius, MathF.Max(1, scale), MathF.Max(1, scale));
        if (amethyst)
            DrawRim(start, end, look.Separator.WithAlpha(.29f).ToAbgr(), radius,
                4 * scale, MathF.Max(1, scale));
    }

    private static void DrawRim(Vector2 start, Vector2 end, uint color, float radius, float inset, float thickness)
    {
        var offset = new Vector2(inset);
        if (start.X + 2 * inset >= end.X || start.Y + 2 * inset >= end.Y) return;
        ImGui.GetWindowDrawList().AddRect(start + offset, end - offset, color,
            MathF.Max(0, radius - inset), ImDrawFlags.RoundCornersAll, thickness);
    }

    private static uint WithOpacity(uint color, float alpha) =>
        (color & 0x00FFFFFFu) | ((uint)MathF.Round(Math.Clamp(alpha, 0, 1) * 255) << 24);
}

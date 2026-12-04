using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;
using Glasswork.Dalamud;
using Glasswork.Glass;

namespace Xaiver.Dalamud;

internal static class XaiverWindowSurface
{
    internal const float NativeRadius = 24f;

    internal static bool ControlButton(string label, bool primary = false)
    {
        if (!Plugin.UsesNativeGlass)
            return ImGui.Button(label, new Vector2(-1, 36));
        return Gw.Button(label, primary ? ButtonStyle.Prominent : ButtonStyle.Glass,
            width: MathF.Max(1f, ImGui.GetContentRegionAvail().X / Frame.Scale));
    }

    // Nested regions tint the existing glass without recapturing and distorting it a second time.
    internal static bool BeginRegion(string id, Vector2 size, bool border, float nativeOpacity,
        uint? customBackground = null)
    {
        var native = Plugin.UsesNativeGlass;
        if (!native && customBackground is null) return ImGui.BeginChild(id, size, border);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, native
            ? Frame.Look.SecondaryBackground.WithAlpha(nativeOpacity).ToAbgr()
            : customBackground.GetValueOrDefault());
        if (native) ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, Frame.Look.RadiusMedium * Frame.Scale);
        try { return ImGui.BeginChild(id, size, border || native); }
        finally
        {
            if (native) ImGui.PopStyleVar();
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
        Gw.ProgressBar(value, width: MathF.Max(1f, ImGui.GetContentRegionAvail().X / Frame.Scale));
    }

    internal static void DrawGlass(GlassworkHost host, float amount)
    {
        var look = host.Look;
        var native = Plugin.UsesNativeGlass;
        if (native && AppearanceCatalog.IsLiquidPalette(look.Name) && !Plugin.HasGlassAccentOverride)
        {
            host.DrawWindowBackground(NativeRadius, 0.5f, look.IsLight);
            return;
        }
        var material = GlassMaterial.ForAppearance(look.IsLight)
            .WithAmount(native ? 0.5f : amount).WithStyle(in look.Glass);
        material.Tint = look.Background.WithAlpha(1f);
        material.TintAmount = MathF.Max(material.TintAmount, native ? 0.60f : 0.72f);
        material = material.Scaled(host.Scale);
        host.Glass.DrawWindowBackground(in material, ImGui.GetStyle().WindowRounding);
        if (AppearanceCatalog.FamilyOf(look.Name) == AppearanceCatalog.Amethyst)
            DrawAmethystFrame(host);
    }

    private static void DrawAmethystFrame(GlassworkHost host)
    {
        var scale = host.Scale;
        var start = ImGui.GetWindowPos();
        var size = ImGui.GetWindowSize();
        var end = start + size;
        var radius = MathF.Max(0, ImGui.GetStyle().WindowRounding);
        var border = host.Look.Separator;
        var draw = ImGui.GetWindowDrawList();
        draw.AddRect(start + new Vector2(2 * scale), end - new Vector2(2 * scale),
            border.WithAlpha(.82f).ToAbgr(), radius, ImDrawFlags.RoundCornersAll, MathF.Max(1, scale));
        draw.AddRect(start + new Vector2(5 * scale), end - new Vector2(5 * scale),
            border.WithAlpha(.27f).ToAbgr(), MathF.Max(0, radius - 3 * scale), ImDrawFlags.RoundCornersAll, MathF.Max(1, scale));
    }
}

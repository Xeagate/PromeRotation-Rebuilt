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

    internal static void DrawGlass(GlassworkHost host, float amount)
    {
        var look = host.Look;
        if (Plugin.UsesNativeGlass)
        {
            host.DrawWindowBackground(NativeRadius, 0.5f, look.IsLight);
            return;
        }
        var material = GlassMaterial.ForAppearance(look.IsLight).WithAmount(amount).WithStyle(in look.Glass);
        material.Tint = look.Background.WithAlpha(1f);
        material.TintAmount = MathF.Max(material.TintAmount, 0.72f);
        material = material.Scaled(host.Scale);
        host.Glass.DrawWindowBackground(in material, ImGui.GetStyle().WindowRounding);
    }
}

using System;
using Dalamud.Bindings.ImGui;
using Glasswork.Dalamud;
using Glasswork.Glass;

namespace Xaiver.Dalamud;

internal static class XaiverWindowSurface
{
    internal static void DrawGlass(GlassworkHost host, float amount)
    {
        var look = host.Look;
        var material = GlassMaterial.ForAppearance(look.IsLight).WithAmount(amount).WithStyle(in look.Glass);
        material.Tint = look.Background.WithAlpha(1f);
        material.TintAmount = MathF.Max(material.TintAmount, 0.72f);
        material = material.Scaled(host.Scale);
        host.Glass.DrawWindowBackground(in material, ImGui.GetStyle().WindowRounding);
    }
}

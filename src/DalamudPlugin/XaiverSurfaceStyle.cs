using System;

namespace Xaiver.Dalamud;

/// <summary>Presentation-only values. No scene capture or render hooks.</summary>
internal static class XaiverSurfaceStyle
{
    internal const int DefaultDensityPercent = 65;

    internal static float Density(int percent) => Math.Clamp(percent, 0, 100) / 100f;

    internal static float PanelOpacity(float density, bool light)
    {
        var unit = float.IsFinite(density) ? Math.Clamp(density, 0, 1) : Density(DefaultDensityPercent);
        return (light ? .78f : .74f) + unit * (light ? .19f : .23f);
    }

    internal static float ControlOpacity(float density, bool light) =>
        Math.Min(.98f, PanelOpacity(density, light) + .095f);

    internal static XaiverColor Composite(XaiverColor paint, XaiverColor background, float opacity) =>
        XaiverColor.Lerp(background, paint, opacity).WithAlpha(1);
}

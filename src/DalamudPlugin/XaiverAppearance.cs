using Dalamud.Bindings.ImGui;

namespace Xaiver.Dalamud;

/// <summary>Presentation data shared by Xaiver windows. Does not capture or sample the game scene.</summary>
internal sealed class XaiverAppearance
{
    internal XaiverLook Look { get; set; } = AppearanceCatalog.Resolve(null);
    internal float Density { get; set; } = XaiverSurfaceStyle.Density(XaiverSurfaceStyle.DefaultDensityPercent);
    internal float PanelOpacity() => XaiverSurfaceStyle.PanelOpacity(Density, Look.IsLight);
    internal float Scale => System.Math.Clamp(ImGui.GetFontSize() / 16f, .75f, 2.5f);
}

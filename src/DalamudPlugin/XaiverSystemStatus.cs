using System;
using Dalamud.Game.Gui.Dtr;
using Dalamud.Game.Text.SeStringHandling;
using XaiverRotation.Engine;

namespace Xaiver.Dalamud;

// Informational only. This service is never used to arm a rotation.
internal sealed class XaiverSystemStatus : IDisposable
{
    private IDtrBarEntry? entry;
    private string? last;
    private bool failed;

    internal void Update(bool enabled, bool compact, bool loggedIn, XaiverModeIndicator indicator)
    {
        if (failed) return;
        try
        {
            if (!enabled || !loggedIn)
            {
                if (entry is not null && entry.Shown) entry.Shown = false;
                return;
            }
            entry ??= Plugin.DtrBar.Get("XaiverRotation");
            var state = indicator switch
            {
                XaiverModeIndicator.PvpOff => "PvP OFF",
                XaiverModeIndicator.Auto => "AUTO",
                XaiverModeIndicator.Manual => "MANUAL",
                XaiverModeIndicator.Practice => "PRACTICE",
                _ => "OFF",
            };
            var text = compact ? $"X: {state}" : $"Xaiver: {state}";
            if (text != last)
            {
                entry.Text = (SeString)text;
                last = text;
            }
            if (!entry.Shown) entry.Shown = true;
        }
        catch (Exception ex)
        {
            failed = true;
            Plugin.Log.Warning(ex, "無法顯示 Xaiver 伺服器資訊列。");
        }
    }

    public void Dispose()
    {
        entry?.Remove();
        entry = null;
    }
}

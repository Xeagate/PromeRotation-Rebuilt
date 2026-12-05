using System;
using Dalamud.Game.Gui.Dtr;
using Dalamud.Game.Text.SeStringHandling;

namespace Xaiver.Dalamud;

// Informational only. This service is never used to arm a rotation.
internal sealed class XaiverSystemStatus : IDisposable
{
    private IDtrBarEntry? entry;
    private string? last;
    private bool failed;

    internal void Update(bool enabled, bool loggedIn, bool pvp, bool training, CombatAutoRotation rotation)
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
            var state = pvp ? "PvP OFF" : !rotation.IsEnabled ? "OFF" :
                training ? "PRACTICE" : rotation.AutomaticTargeting ? "AUTO" : "MANUAL";
            if (state != last)
            {
                entry.Text = (SeString)$"Xaiver: {state}";
                last = state;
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

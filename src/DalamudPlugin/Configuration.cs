using System;
using System.Collections.Generic;
using Dalamud.Configuration;

namespace Xaiver.Dalamud;

public enum RotationProvider
{
    XaiverBuiltIn = 0
}

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 2;

    public Dictionary<uint, HashSet<uint>> DisabledSkillsByJob { get; set; } = new();

    public string Appearance { get; set; } = "Neutral";

    public bool MachinistAreaMode { get; set; }
    public bool RangedAreaMode { get; set; }
    public bool MeleeAreaMode { get; set; }
    public bool CasterAreaMode { get; set; }
    public bool HealerAreaMode { get; set; }
    public bool TankAreaMode { get; set; }

    internal bool AreaFor(uint job) => job == 31 ? MachinistAreaMode : job is 23 or 38 ? RangedAreaMode : job is 20 or 22 or 30 or 34 or 39 or 41 ? MeleeAreaMode : job is 25 or 27 or 35 or 42 ? CasterAreaMode : job is 24 or 28 or 33 or 40 ? HealerAreaMode : TankAreaMode;

    internal void SetAreaFor(uint job, bool area)
    {
        if (job == 31) MachinistAreaMode = area;
        else if (job is 23 or 38) RangedAreaMode = area;
        else if (job is 20 or 22 or 30 or 34 or 39 or 41) MeleeAreaMode = area;
        else if (job is 25 or 27 or 35 or 42) CasterAreaMode = area;
        else if (job is 24 or 28 or 33 or 40) HealerAreaMode = area;
        else TankAreaMode = area;
        Save();
    }

    public bool QuickShowCooldown { get; set; } = true;
    public bool QuickShowTrace { get; set; } = true;

    public bool ShowAdvancedDiagnostics { get; set; } = true;

    // New and existing installations use Xaiver's independently implemented provider by default.
    // A provider selection is not a claim that a job profile or live host adapter is available.
    public RotationProvider DefaultRotationProvider { get; set; } = RotationProvider.XaiverBuiltIn;

    public void Save() => Plugin.PluginInterface.SavePluginConfig(this);
}

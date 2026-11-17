using System;
using Dalamud.Configuration;

namespace Xaiver.Dalamud;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    public bool ShowAdvancedDiagnostics { get; set; } = true;

    public void Save() => Plugin.PluginInterface.SavePluginConfig(this);
}

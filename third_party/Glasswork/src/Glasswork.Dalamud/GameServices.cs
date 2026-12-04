using System;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace Glasswork.Dalamud;

/// <summary>The Dalamud services the game kit, the accent reader and the game theme follower use, asked of the plugin's interface on first use.</summary>
internal sealed class GameServices
{
    /// <summary>The texture provider game icons load through and images for accents decode through.</summary>
    [PluginService]
    public ITextureProvider? Textures { get; set; }

    /// <summary>The data manager the game's sheets are read through.</summary>
    [PluginService]
    public IDataManager? Data { get; set; }

    /// <summary>The readback provider an image's pixels come back through for accents.</summary>
    [PluginService]
    public ITextureReadbackProvider? Readback { get; set; }

    /// <summary>The game config the game's window theme is read from.</summary>
    [PluginService]
    public IGameConfig? Config { get; set; }

    /// <summary>
    /// The services of <paramref name="pluginInterface"/>: asked of it as a service provider first, and injected into
    /// the properties when that leaves one missing.
    /// </summary>
    public static GameServices From(IDalamudPluginInterface pluginInterface)
    {
        var services = new GameServices
        {
            Textures = pluginInterface.GetService(typeof(ITextureProvider)) as ITextureProvider,
            Data = pluginInterface.GetService(typeof(IDataManager)) as IDataManager,
            Readback = pluginInterface.GetService(typeof(ITextureReadbackProvider)) as ITextureReadbackProvider,
            Config = pluginInterface.GetService(typeof(IGameConfig)) as IGameConfig,
        };
        if (services.Textures == null || services.Data == null || services.Readback == null || services.Config == null)
        {
            pluginInterface.Inject(services);
        }

        return services;
    }

    /// <summary>The texture provider, or an exception that says Dalamud did not provide it.</summary>
    public ITextureProvider RequireTextures() => Textures ?? throw new InvalidOperationException("Dalamud provided no ITextureProvider to this plugin.");

    /// <summary>The data manager, or an exception that says Dalamud did not provide it.</summary>
    public IDataManager RequireData() => Data ?? throw new InvalidOperationException("Dalamud provided no IDataManager to this plugin.");

    /// <summary>The readback provider, or an exception that says Dalamud did not provide it.</summary>
    public ITextureReadbackProvider RequireReadback() => Readback ?? throw new InvalidOperationException("Dalamud provided no ITextureReadbackProvider to this plugin.");
}

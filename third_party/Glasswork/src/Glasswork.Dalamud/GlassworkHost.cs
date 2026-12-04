using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Glasswork.Backend;
using Glasswork.Glass;

namespace Glasswork.Dalamud;

/// <summary>
/// One per plugin: wires Glasswork to Dalamud's device, fonts, UI scale and reduced motion setting, and opens the
/// <see cref="Frame"/> widgets read. Create it in the plugin constructor, call <see cref="BeginFrame"/> first and
/// <see cref="EndFrame"/> last in every <c>UiBuilder.Draw</c>, and unsubscribe your draw handler before disposing it,
/// so no glass callback is recorded after the layer's memory is gone.
/// </summary>
public sealed partial class GlassworkHost : IDisposable
{
    private readonly IPluginLog log;
    private readonly IUiBuilder uiBuilder;
    private readonly IDalamudPluginInterface pluginInterface;
    private Look look = Look.NeutralDark();
    private bool disposed;
    private GameServices? gameServices;
    private GameIcons? icons;
    private GameTooltips? tooltips;

    /// <summary>Creates the host for a plugin.</summary>
    /// <param name="pluginInterface">The plugin's Dalamud interface; its UI builder provides the device, the font atlas and the events.</param>
    /// <param name="log">The plugin's log, where the layer and the fonts report what turned on or off.</param>
    public GlassworkHost(IDalamudPluginInterface pluginInterface, IPluginLog log)
    {
        ArgumentNullException.ThrowIfNull(pluginInterface);
        ArgumentNullException.ThrowIfNull(log);
        this.pluginInterface = pluginInterface;
        this.log = log;
        uiBuilder = pluginInterface.UiBuilder;
        var builder = uiBuilder;
        Action<string, Exception?> report = (message, exception) => Log(log, message, exception);
        Glass = new GlassLayer(() => builder.DeviceHandle, report);
        Fonts = new DalamudFontSource(uiBuilder.FontAtlas, report);
        uiBuilder.ResizeBuffers += OnResizeBuffers;
        World = new GameWorldProjector(pluginInterface);
        chosen = look;
    }

    /// <summary>The glass layer, for drawing glass behind shapes and windows.</summary>
    public GlassLayer Glass { get; }

    /// <summary>The fonts text draws with: Dalamud handles per face, weight and size on the plugin's own atlas.</summary>
    public DalamudFontSource Fonts { get; }

    /// <summary>
    /// The inspector that makes this plugin's Glasswork screens explain themselves: off until Ctrl+Shift+I (its
    /// <see cref="Inspector.Hotkey"/>) or <see cref="Inspector.Toggle"/> turns it on. <see cref="BeginFrame"/> checks the
    /// hotkey and starts its recording, <see cref="EndFrame"/> draws it; while it is off it costs the hotkey check.
    /// </summary>
    public Inspector Inspector { get; } = new();

    /// <summary>
    /// The plugin's command palette, drawn by <see cref="EndFrame"/> over every window: give it commands with
    /// <see cref="CommandPalette.SetCommands"/> and act on <see cref="CommandPalette.Chosen"/>; Ctrl+P (its
    /// <see cref="CommandPalette.Hotkey"/>) or <see cref="CommandPalette.Open"/> opens it. Until it has commands it
    /// leaves the hotkey alone and costs a check.
    /// </summary>
    public CommandPalette Palette { get; } = new();

    /// <summary>
    /// Game icons by id through Dalamud's texture provider, created from the plugin's services the first time it is
    /// read: <see cref="GwGame.Icon"/> draws through it. Icons stay cached while drawn and are let go after twenty
    /// seconds undrawn.
    /// </summary>
    public GameIcons Icons => icons ??= new GameIcons(GameKitServices().RequireTextures());

    /// <summary>
    /// Game tooltips for items and actions from the game's sheets in the client's language, created from the plugin's
    /// services the first time it is read: <see cref="GwGame.ItemTooltip"/> and <see cref="GwGame.ActionTooltip"/>
    /// draw through it. Each id's content is built once and kept for the host's lifetime.
    /// </summary>
    public GameTooltips Tooltips => tooltips ??= new GameTooltips(GameKitServices().RequireData(), Icons);

    /// <summary>
    /// The game's camera, screen and windows for world overlays: pass it to <see cref="WorldOverlay.Begin"/>. It asks
    /// Dalamud for its services the first time a frame reads it, so a plugin that never draws in the world pays nothing.
    /// </summary>
    public GameWorldProjector World { get; }

    /// <summary>
    /// The Look widgets read tokens from: the dark Neutral Look until the plugin sets its own. Never null. While
    /// <see cref="FollowGameTheme"/> or <see cref="FollowDalamudStyle"/> is on, a Look set here is restyled at once and the
    /// one read back is the restyled copy.
    /// </summary>
    public Look Look
    {
        get => look;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetLook(value);
        }
    }

    /// <summary>The user's UI scale; every length authored in logical units is multiplied by it.</summary>
    public float Scale => ImGuiHelpers.GlobalScale;

    /// <summary>Whether the user asked for reduced motion.</summary>
    public bool ReducedMotion => uiBuilder.ShouldUseReducedMotion;

    /// <summary>
    /// Call first in <c>UiBuilder.Draw</c>: copies the reduced motion setting into the Look and the layer, starts the
    /// layer's and the fonts' frame, opens <see cref="Frame"/> with the Look, the fonts, the glass, the scale and
    /// ImGui's timing, then checks the <see cref="Inspector"/>'s hotkey and starts its recording when it is on.
    /// Before all that it refreshes <see cref="Themes"/> when its file watcher saw a change, and restyles the Look when
    /// the game's theme or Dalamud's style changed while it follows them.
    /// </summary>
    public void BeginFrame()
    {
        if (disposed)
        {
            return;
        }

        RefreshThemes();
        RestyleWhenAsked();
        var reducedMotion = uiBuilder.ShouldUseReducedMotion;
        look.ReduceMotion = reducedMotion;
        Glass.ReducedMotion = reducedMotion;
        Glass.BeginFrame();
        Fonts.BeginFrame();
        Frame.Begin(look, Fonts, Glass, Scale, ImGui.GetIO().DeltaTime, ImGui.GetFrameCount());
        Inspector.BeginFrame();
        GwGame.Host = this;
    }

    /// <summary>Call last in <c>UiBuilder.Draw</c>, after every widget and window: draws the toasts and the <see cref="Inspector"/> when it is on, then closes <see cref="Frame"/>.</summary>
    public void EndFrame()
    {
        if (disposed)
        {
            return;
        }

        Gw.DrawEffects();
        Palette.Draw(out _);
        Gw.DrawToasts();
        Inspector.EndFrame();
        Frame.End();
    }

    /// <summary>
    /// Glass behind the current <c>NoBackground</c> window, in the appearance and amount given, with the
    /// <see cref="Look"/>'s glass style applied, scaled by <see cref="Scale"/>. It covers the whole window and lands at
    /// the front of the window's draw list, so the title bar <c>ImGui.Begin</c> drew, and everything the window draws,
    /// renders over it, crisp (<see cref="GlassLayer.DrawWindowBackground"/>).
    /// </summary>
    /// <param name="radius">The corner radius in logical units.</param>
    /// <param name="amount">The clear-to-tinted slider, 0 to 1; 0.5 is the preset unchanged.</param>
    /// <param name="lightAppearance">True for the light tuning made for dark ink.</param>
    public void DrawWindowBackground(float radius, float amount, bool lightAppearance)
    {
        if (disposed)
        {
            return;
        }

        var scale = Scale;
        var material = GlassMaterial.ForAppearance(lightAppearance).WithAmount(amount).WithStyle(in look.Glass).Scaled(scale);
        Glass.DrawWindowBackground(in material, radius * scale);
    }

    /// <summary>Unsubscribes from the resize, style and game config events, stops the themes folder's watcher, turns the inspector off, then disposes the fonts and the layer with its GPU objects, in that order.</summary>
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        uiBuilder.ResizeBuffers -= OnResizeBuffers;
        StopFollowing();
        CloseThemes();
        Inspector.Enabled = false;
        if (GwGame.Host == this)
        {
            GwGame.Host = null;
        }

        icons?.Clear();
        Fonts.Dispose();
        Glass.Dispose();
    }

    private static void Log(IPluginLog log, string message, Exception? exception)
    {
        if (exception == null)
        {
            log.Information(message);
            return;
        }

        log.Error(exception, message);
    }

    private void OnResizeBuffers() => Glass.ReleaseResources();

    private GameServices GameKitServices() => gameServices ??= GameServices.From(pluginInterface);
}

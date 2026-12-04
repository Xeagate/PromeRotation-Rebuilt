using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Glasswork.Backend;
using Glasswork.Game;

namespace Glasswork.Dalamud;

/// <summary>
/// The game's camera and screen for <see cref="WorldOverlay"/>: <see cref="GlassworkHost.World"/>. It projects through
/// <c>IGameGui.WorldToScreen</c>, reports the main viewport, the active camera's position, and the rects of the game's
/// visible windows, gathered from the game's unit manager once per ImGui frame on first use. While the game hides its
/// UI (the player's toggle, group pose, cutscenes) nothing projects and the viewport is empty unless
/// <see cref="ShowInHiddenUi"/> is set; while logged out or between areas nothing ever does. Read it on the draw
/// thread only. The plugin's services are injected the first time a frame asks for them.
/// </summary>
public sealed class GameWorldProjector : IWorldProjector
{
    private readonly IDalamudPluginInterface pluginInterface;
    private readonly GameScreen gameScreen = new();
    private Services? services;
    private bool servicesTried;
    private Vector3 cameraPosition;
    private int refreshedFrame = -1;

    internal GameWorldProjector(IDalamudPluginInterface pluginInterface)
    {
        this.pluginInterface = pluginInterface;
    }

    /// <summary>Whether overlays keep drawing while the game hides its UI, in group pose and in cutscenes. Off by default.</summary>
    public bool ShowInHiddenUi { get; set; }

    /// <summary>ImGui's main viewport, the game's screen; empty while overlays should not draw.</summary>
    public Rect Viewport
    {
        get
        {
            Refresh();
            return gameScreen.Viewport(ShowInHiddenUi);
        }
    }

    /// <summary>The active camera's position in world units, as of this frame.</summary>
    public Vector3 CameraPosition
    {
        get
        {
            Refresh();
            return cameraPosition;
        }
    }

    /// <summary>
    /// <c>IGameGui.WorldToScreen</c>: false behind the camera, and for every point while overlays should not draw. A
    /// point in front of the camera but off the screen projects and returns true.
    /// </summary>
    public bool TryProject(Vector3 world, out Vector2 screen)
    {
        Refresh();
        if (services is null || !gameScreen.Draws(ShowInHiddenUi))
        {
            screen = default;
            return false;
        }

        return services.GameGui.WorldToScreen(world, out screen, out _);
    }

    /// <summary>True when one of the game's visible windows overlaps <paramref name="screenRect"/>.</summary>
    public bool IsHidden(Rect screenRect)
    {
        Refresh();
        return gameScreen.IsHidden(screenRect);
    }

    /// <summary>Writes the game's visible windows that overlap <paramref name="screenRect"/>, as many as fit, and returns how many.</summary>
    public int CoveringRects(Rect screenRect, Span<Rect> destination)
    {
        Refresh();
        return gameScreen.CoveringRects(screenRect, destination);
    }

    private void Refresh()
    {
        var frame = ImGui.GetFrameCount();
        if (frame == refreshedFrame)
        {
            return;
        }

        refreshedFrame = frame;
        var current = Resolve();
        if (current is null)
        {
            gameScreen.BeginFrame(Rect.Empty, default);
            return;
        }

        var viewport = ImGui.GetMainViewport();
        var condition = current.Condition;
        var state = new GameUiState(
            current.ClientState.IsLoggedIn,
            current.GameGui.GameUiHidden,
            current.ClientState.IsGPosing,
            condition[ConditionFlag.OccupiedInCutSceneEvent] || condition[ConditionFlag.WatchingCutscene] || condition[ConditionFlag.WatchingCutscene78],
            condition[ConditionFlag.BetweenAreas] || condition[ConditionFlag.BetweenAreas51]);
        gameScreen.BeginFrame(Rect.FromSize(viewport.Pos, viewport.Size), in state);
        if (!state.LoggedIn)
        {
            return;
        }

        GatherWindows();
        ReadCamera();
    }

    private Services? Resolve()
    {
        if (servicesTried)
        {
            return services;
        }

        servicesTried = true;
        var injected = new Services();
        services = pluginInterface.Inject(injected) ? injected : null;
        return services;
    }

    private unsafe void GatherWindows()
    {
        var stage = AtkStage.Instance();
        if (stage == null || stage->RaptureAtkUnitManager == null)
        {
            return;
        }

        ref var units = ref stage->RaptureAtkUnitManager->AllLoadedUnitsList;
        var entries = units.Entries;
        var count = Math.Min((int)units.Count, entries.Length);
        for (var index = 0; index < count; index++)
        {
            var unit = entries[index].Value;
            if (unit == null || !unit->IsVisible || unit->RootNode == null || !unit->RootNode->IsVisible())
            {
                continue;
            }

            var root = unit->RootNode;
            gameScreen.AddWindow(unit->Name, unit->X, unit->Y, root->Width, root->Height, unit->Scale);
        }
    }

    private unsafe void ReadCamera()
    {
        var manager = CameraManager.Instance();
        if (manager == null)
        {
            return;
        }

        var camera = manager->GetActiveCamera();
        if (camera == null)
        {
            return;
        }

        cameraPosition = camera->SceneCamera.Position;
    }

    private sealed class Services
    {
        [PluginService]
        public IGameGui GameGui { get; private set; } = null!;

        [PluginService]
        public IClientState ClientState { get; private set; } = null!;

        [PluginService]
        public ICondition Condition { get; private set; } = null!;
    }
}

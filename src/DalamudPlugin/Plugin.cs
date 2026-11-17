using Dalamud.Game.Command;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Interface.Windowing;

namespace PromeRotation.Rebuilt.Dalamud;

public sealed class Plugin : IDalamudPlugin
{
    private const string CommandName = "/prrebuilt";

    [PluginService]
    internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;

    [PluginService]
    internal static ICommandManager CommandManager { get; private set; } = null!;

    [PluginService]
    internal static IPluginLog Log { get; private set; } = null!;

    private readonly WindowSystem windowSystem = new("PromeRotationRebuilt");
    private readonly StatusWindow statusWindow = new();

    public Plugin()
    {
        windowSystem.AddWindow(statusWindow);

        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open the PromeRotation Rebuilt read-only status window."
        });

        PluginInterface.UiBuilder.Draw += windowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;

        Log.Information("PromeRotation Rebuilt API 15 read-only shell loaded.");
    }

    public void Dispose()
    {
        PluginInterface.UiBuilder.Draw -= windowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;
        CommandManager.RemoveHandler(CommandName);
        windowSystem.RemoveAllWindows();

        Log.Information("PromeRotation Rebuilt API 15 read-only shell unloaded.");
    }

    private void OnCommand(string command, string arguments) => ToggleMainUi();

    private void ToggleMainUi() => statusWindow.Toggle();
}

using Dalamud.Game.Command;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Interface.Windowing;

namespace Xaiver.Dalamud;

public sealed class Plugin : IDalamudPlugin
{
    private const string CommandName = "/xaiver";

    [PluginService]
    internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;

    [PluginService]
    internal static ICommandManager CommandManager { get; private set; } = null!;

    [PluginService]
    internal static IPluginLog Log { get; private set; } = null!;

    [PluginService]
    internal static IClientState ClientState { get; private set; } = null!;

    [PluginService]
    internal static IObjectTable ObjectTable { get; private set; } = null!;

    [PluginService]
    internal static ICondition Condition { get; private set; } = null!;

    [PluginService]
    internal static IJobGauges JobGauges { get; private set; } = null!;

    [PluginService]
    internal static ITargetManager TargetManager { get; private set; } = null!;

    [PluginService]
    internal static IDataManager DataManager { get; private set; } = null!;

    [PluginService]
    internal static IFramework Framework { get; private set; } = null!;

    public Configuration Configuration { get; }
    private readonly WindowSystem windowSystem = new("XaiverRotation");
    private readonly StatusWindow statusWindow;
    private readonly SettingsWindow settingsWindow;
    private readonly MachinistAutoRotation autoRotation = new();

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        statusWindow = new StatusWindow(Configuration, autoRotation);
        settingsWindow = new SettingsWindow(Configuration);
        windowSystem.AddWindow(statusWindow);
        windowSystem.AddWindow(settingsWindow);

        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open XaiverRotation. /xaiver start, /xaiver stop, or /xaiver toggle controls automatic rotation."
        });

        PluginInterface.UiBuilder.Draw += windowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleSettingsUi;
        Framework.Update += OnFrameworkUpdate;

        Log.Information("XaiverRotation API 15 loaded.");
    }

    public void Dispose()
    {
        Framework.Update -= OnFrameworkUpdate;
        autoRotation.Stop();
        PluginInterface.UiBuilder.Draw -= windowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleSettingsUi;
        CommandManager.RemoveHandler(CommandName);
        windowSystem.RemoveAllWindows();

        Log.Information("XaiverRotation API 15 unloaded.");
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        if (!autoRotation.IsRunning)
            return;
        if (!statusWindow.IsOpen)
        {
            autoRotation.Stop("Stopped when the Xaiver window closed.");
            return;
        }
        try
        {
            autoRotation.Update();
        }
        catch (System.Exception ex)
        {
            autoRotation.Stop("Stopped after an execution error.");
            Log.Error(ex, "Machinist automatic rotation stopped.");
        }
    }

    private void OnCommand(string command, string arguments)
    {
        switch (arguments.Trim().ToLowerInvariant())
        {
            case "start":
                StartRotation();
                break;
            case "stop":
                autoRotation.Stop();
                break;
            case "toggle":
                if (autoRotation.IsRunning)
                    autoRotation.Stop();
                else
                    StartRotation();
                break;
            case "":
                ToggleMainUi();
                break;
        }
    }

    private void StartRotation()
    {
        statusWindow.IsOpen = true;
        if (!autoRotation.IsRunning)
            autoRotation.Start(Configuration.MachinistAreaMode);
    }

    private void ToggleMainUi() => statusWindow.Toggle();

    private void ToggleSettingsUi() => settingsWindow.Toggle();
}

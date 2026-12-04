using Dalamud.Bindings.ImGui;
using Dalamud.Game.Command;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Interface.Windowing;
using Glasswork.Dalamud;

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
    private readonly GlassworkHost glasswork;
    private readonly StatusWindow statusWindow;
    private readonly SettingsWindow settingsWindow;
    private readonly ControlWindow controlWindow;
    private readonly MachinistAutoRotation autoRotation = new();

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        glasswork = new GlassworkHost(PluginInterface, Log);
        statusWindow = new StatusWindow(Configuration, autoRotation, glasswork);
        settingsWindow = new SettingsWindow(Configuration, glasswork);
        controlWindow = new ControlWindow(Configuration, autoRotation, glasswork, () => statusWindow.IsOpen = true);
        statusWindow.OpenControl = () => controlWindow.IsOpen = true;
        windowSystem.AddWindow(controlWindow);
        windowSystem.AddWindow(statusWindow);
        windowSystem.AddWindow(settingsWindow);

        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open XaiverRotation. Use /xaiver control for the compact panel, /xaiver settings for appearance, and /xaiver toggle for quick start/stop."
        });

        PluginInterface.UiBuilder.Draw += DrawWindows;
        PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleSettingsUi;
        Framework.Update += OnFrameworkUpdate;

        Log.Information("XaiverRotation API 15 loaded.");
    }

    public void Dispose()
    {
        Framework.Update -= OnFrameworkUpdate;
        autoRotation.Stop();
        PluginInterface.UiBuilder.Draw -= DrawWindows;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleSettingsUi;
        CommandManager.RemoveHandler(CommandName);
        windowSystem.RemoveAllWindows();
        glasswork.Dispose();

        Log.Information("XaiverRotation API 15 unloaded.");
    }

    private void DrawWindows()
    {
        if (!statusWindow.IsOpen && !settingsWindow.IsOpen && !controlWindow.IsOpen)
            return;

        var look = settingsWindow.SelectedLook;
        if (glasswork.Look != look)
            glasswork.Look = look;

        glasswork.BeginFrame();
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, look.RadiusMedium * glasswork.Scale);
        ImGui.PushStyleColor(ImGuiCol.Text, look.Label.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.TextDisabled, look.SecondaryLabel.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.TitleBg, look.Background.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.TitleBgCollapsed, look.Background.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.TitleBgActive, look.SecondaryBackground.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.PopupBg, look.Background.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.FrameBg, look.SecondaryBackground.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, look.TertiaryBackground.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, look.TertiaryBackground.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.Button, look.SecondaryBackground.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, look.TertiaryBackground.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, look.TertiaryBackground.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.Header, look.Fill.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.HeaderHovered, look.TertiaryBackground.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.HeaderActive, look.TertiaryBackground.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.Separator, look.Separator.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.CheckMark, look.Accent.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.SliderGrab, look.Accent.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.SliderGrabActive, look.Accent.ToAbgr());
        try
        {
            windowSystem.Draw();
        }
        finally
        {
            ImGui.PopStyleColor(19);
            ImGui.PopStyleVar();
            glasswork.EndFrame();
        }
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        if (!autoRotation.IsRunning)
            return;
        if (!statusWindow.IsOpen && !controlWindow.IsOpen)
        {
            autoRotation.Stop("Stopped when both Xaiver control windows closed.");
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
            case "control":
                controlWindow.Toggle();
                break;
            case "settings":
                settingsWindow.IsOpen = true;
                break;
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
        if (!controlWindow.IsOpen)
            statusWindow.IsOpen = true;
        if (!autoRotation.IsRunning)
            autoRotation.Start(Configuration.MachinistAreaMode);
    }

    private void ToggleMainUi() => statusWindow.Toggle();

    private void ToggleSettingsUi() => settingsWindow.Toggle();
}

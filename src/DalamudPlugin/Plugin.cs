using Dalamud;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Utility;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Command;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Interface.Windowing;
using Glasswork.Dalamud;
using PromeRotation.Rebuilt.Engine;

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

    [PluginService]
    internal static IPartyList PartyList { get; private set; } = null!;

    [PluginService]
    internal static ITextureProvider Textures { get; private set; } = null!;

    private static Configuration? skillConfiguration;

    internal static bool AllowsSkill(uint row, uint adjusted = 0) => XaiverSkillSwitches.Allows(
        skillConfiguration?.DisabledSkillsByJob, ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0, row, adjusted);

    internal static bool RotationEnabledFor(uint job) => skillConfiguration?.RotationEnabledFor(job) == true;

    internal static XaiverActionTrace Trace { get; } = new();

    public Configuration Configuration { get; }
    private readonly WindowSystem windowSystem = new("XaiverRotation");
    private readonly GlassworkHost glasswork;
    private readonly IFontHandle uiFont;
    private readonly StatusWindow statusWindow;
    private readonly SettingsWindow settingsWindow;
    private readonly ControlWindow controlWindow;
    private readonly ActionHudWindow actionHud;
    private readonly FloatingControlWindow floatingControl;
    private readonly CombatAutoRotation autoRotation = new();

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        skillConfiguration = Configuration;
        uiFont = PluginInterface.UiBuilder.FontAtlas.NewDelegateFontHandle(e => e.OnPreBuild(toolkit =>
        {
            var config = new SafeFontConfig
            {
                FontNo = 3, // Noto Sans CJK TC in Dalamud’s NotoSansCJK-Regular collection.
                SizePx = UiBuilder.DefaultFontSizePx,
                GlyphRanges = ImGuiHelpers.CreateImGuiRangesFrom(UiZhTw.FontRanges()),
            };
            toolkit.Font = toolkit.AddDalamudAssetFont(DalamudAsset.NotoSansCjkRegular, config);
        }));
        glasswork = new GlassworkHost(PluginInterface, Log);
        statusWindow = new StatusWindow(Configuration, autoRotation, glasswork);
        settingsWindow = new SettingsWindow(Configuration, glasswork);
        controlWindow = new ControlWindow(Configuration, autoRotation, glasswork, () => statusWindow.IsOpen = true);
        actionHud = new ActionHudWindow(glasswork);
        floatingControl = new FloatingControlWindow(autoRotation, glasswork, StartRotation,
            () => controlWindow.IsOpen = true, () => settingsWindow.IsOpen = true, () => SetFloating(false));
        floatingControl.IsOpen = Configuration.FloatingControlVisible;
        statusWindow.ToggleFloating = () => SetFloating(!floatingControl.IsOpen);
        settingsWindow.SetFloating = SetFloating;
        statusWindow.OpenControl = () => controlWindow.IsOpen = true;
        statusWindow.OpenSettings = () => settingsWindow.IsOpen = true;
        statusWindow.ToggleHud = () => actionHud.Toggle();
        controlWindow.ToggleHud = () => actionHud.Toggle();
        controlWindow.OpenShortcuts = statusWindow.OpenShortcuts;
        settingsWindow.OpenControl = () => controlWindow.IsOpen = true;
        settingsWindow.OpenShortcuts = statusWindow.OpenShortcuts;
        windowSystem.AddWindow(actionHud);
        windowSystem.AddWindow(floatingControl);
        windowSystem.AddWindow(controlWindow);
        windowSystem.AddWindow(statusWindow);
        windowSystem.AddWindow(settingsWindow);

        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "開啟 XaiverRotation。/xaiver control：小型控制；/xaiver settings：外觀設定；/xaiver toggle：快速啟停；/xaiver hud：技能顯示；/xaiver hotkeys：快捷列巨集；/xaiver float：懸浮窗。"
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
        uiFont.Dispose();

        Log.Information("XaiverRotation API 15 unloaded.");
    }

    private void DrawWindows()
    {
        if (!statusWindow.IsOpen && !settingsWindow.IsOpen && !controlWindow.IsOpen && !actionHud.IsOpen && !floatingControl.IsOpen)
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
            using (uiFont.Push())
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
        if (!statusWindow.IsOpen && !controlWindow.IsOpen && !floatingControl.IsOpen)
        {
            autoRotation.Stop("所有 Xaiver 控制視窗都已關閉，自動循環已停止。");
            return;
        }
        try
        {
            autoRotation.Update();
        }
        catch (System.Exception ex)
        {
            autoRotation.Stop("執行發生錯誤，自動循環已停止。");
            Log.Error(ex, "Xaiver automatic rotation stopped.");
        }
    }

    private void OnCommand(string command, string arguments)
    {
        switch (arguments.Trim().ToLowerInvariant())
        {
            case "control":
                controlWindow.Toggle();
                break;
            case "float":
                SetFloating(!floatingControl.IsOpen);
                break;
            case "hud":
                actionHud.Toggle();
                break;
            case "settings":
                settingsWindow.IsOpen = true;
                break;
            case "hotkeys":
                statusWindow.OpenShortcuts();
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

    private void SetFloating(bool visible)
    {
        floatingControl.IsOpen = visible;
        if (Configuration.FloatingControlVisible != visible)
        {
            Configuration.FloatingControlVisible = visible;
            Configuration.Save();
        }
        if (!visible && autoRotation.IsRunning && !statusWindow.IsOpen && !controlWindow.IsOpen)
            autoRotation.Stop("已隱藏最後一個控制視窗，自動循環已停止。");
    }

    private void StartRotation()
    {
        if (!controlWindow.IsOpen && !floatingControl.IsOpen)
            statusWindow.IsOpen = true;
        if (!autoRotation.IsRunning)
            autoRotation.Start(Configuration.AreaFor(ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0));
    }

    private void ToggleMainUi() => statusWindow.Toggle();

    private void ToggleSettingsUi() => settingsWindow.Toggle();
}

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
using Glasswork.Backend;
using Glasswork.Dalamud;
using PromeRotation.Rebuilt.Engine;

namespace Xaiver.Dalamud;

public sealed class Plugin : IDalamudPlugin
{
    private const string CommandName = "/xaiver";
    internal const string BrandArtworkResource = "Xaiver.Dalamud.Assets.BrandArtwork.png";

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
    internal static IBuddyList BuddyList { get; private set; } = null!;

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

    internal static XaiverTargetPriority AutoTargetPriority =>
        skillConfiguration?.AutomaticTargetPriority is (XaiverTargetPriority.HighestHp or XaiverTargetPriority.LowestHp or
            XaiverTargetPriority.HighestHpPercent or XaiverTargetPriority.LowestHpPercent) && skillConfiguration is { } config
            ? config.AutomaticTargetPriority : XaiverTargetPriority.HighestHp;
    internal static bool AllowsSkill(uint row, uint adjusted = 0) => XaiverSkillSwitches.Allows(
        skillConfiguration?.DisabledSkillsByJob, ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0, row, adjusted);

    internal static bool RotationEnabledFor(uint job) => skillConfiguration?.RotationEnabledFor(job) == true;
    internal static XaiverBardSongDurations BardSongDurations =>
        skillConfiguration?.BardSongDurations ?? XaiverBardSongDurations.Default;

    internal static bool UsesNativeGlass => skillConfiguration?.UseNativeGlass == true;
    internal static bool HasGlassAccentOverride => skillConfiguration?.AppearanceAccent is > 0 and <= 0xFFFFFF;

    internal static XaiverActionTrace Trace { get; } = new();
    internal static bool ShowsSkillPressFeedback => skillConfiguration?.ShowSkillPressFeedback ?? true;

    public Configuration Configuration { get; }
    private readonly WindowSystem windowSystem = new("XaiverRotation");
    private readonly GlassworkHost glasswork;
    private readonly ImGuiFontSource traditionalChineseWidgets = new();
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
        floatingControl = new FloatingControlWindow(Configuration, autoRotation, glasswork, StartRotation,
            () => settingsWindow.IsOpen = true, () => SetFloating(false));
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
            HelpMessage = "開啟 XaiverRotation。/xaiver control：小型控制；/xaiver settings：外觀設定；/xaiver toggle：快速啟停；/xaiver hud：技能顯示；/xaiver hotkeys：快捷列巨集；/xaiver float：懸浮窗；/xaiver card：占星向手動選擇的焦點隊友發一張攻擊卡。"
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

        var native = UsesNativeGlass;
        SetBackground(statusWindow);
        SetBackground(settingsWindow);
        SetBackground(controlWindow);
        SetBackground(actionHud);
        // The floating controller has its own dark Liquid profile, independent of the other windows.
        floatingControl.Flags |= ImGuiWindowFlags.NoBackground;
        glasswork.BeginFrame();
        var titleOpacity = native ? 0.62f : 1f;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding,
            (native ? XaiverWindowSurface.NativeRadius : look.RadiusMedium) * glasswork.Scale);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1f);
        var colorCount = 0;
        Push(ImGuiCol.Text, look.Label);
        Push(ImGuiCol.TextDisabled, look.SecondaryLabel);
        Push(ImGuiCol.WindowBg, look.Background.WithAlpha(1f));
        Push(ImGuiCol.PopupBg, look.Background.WithAlpha(1f));
        Push(ImGuiCol.TitleBg, look.Background.WithAlpha(titleOpacity));
        Push(ImGuiCol.TitleBgCollapsed, look.Background.WithAlpha(titleOpacity));
        Push(ImGuiCol.TitleBgActive, look.SecondaryBackground.WithAlpha(titleOpacity));
        Push(ImGuiCol.FrameBg, look.SecondaryBackground.WithAlpha(1f));
        Push(ImGuiCol.FrameBgHovered, look.TertiaryBackground.WithAlpha(1f));
        Push(ImGuiCol.FrameBgActive, look.TertiaryBackground.WithAlpha(1f));
        Push(ImGuiCol.Button, look.SecondaryBackground.WithAlpha(1f));
        Push(ImGuiCol.ButtonHovered, look.TertiaryBackground.WithAlpha(1f));
        Push(ImGuiCol.ButtonActive, look.TertiaryBackground.WithAlpha(1f));
        Push(ImGuiCol.Header, look.Fill);
        Push(ImGuiCol.HeaderHovered, look.TertiaryBackground.WithAlpha(1f));
        Push(ImGuiCol.HeaderActive, look.TertiaryBackground.WithAlpha(1f));
        Push(ImGuiCol.Border, look.Separator);
        Push(ImGuiCol.Separator, look.Separator);
        Push(ImGuiCol.Tab, look.SecondaryBackground.WithAlpha(1f));
        Push(ImGuiCol.TabHovered, Glasswork.Color.Lerp(look.Background, look.Accent, 0.22f).WithAlpha(1f));
        Push(ImGuiCol.TabActive, Glasswork.Color.Lerp(look.Background, look.Accent, 0.32f).WithAlpha(1f));
        Push(ImGuiCol.TextSelectedBg, look.Accent.WithAlpha(0.28f));
        Push(ImGuiCol.CheckMark, look.Accent);
        Push(ImGuiCol.SliderGrab, look.Accent);
        Push(ImGuiCol.SliderGrabActive, look.Accent);
        try
        {
            using (uiFont.Push())
            {
                // Native Glasswork widgets reuse Xaiver's active Traditional Chinese font.
                Frame.Begin(look, traditionalChineseWidgets, glasswork.Glass, glasswork.Scale,
                    ImGui.GetIO().DeltaTime, ImGui.GetFrameCount());
                windowSystem.Draw();
            }
        }
        finally
        {
            ImGui.PopStyleColor(colorCount);
            ImGui.PopStyleVar(2);
            glasswork.EndFrame();
        }

        void Push(ImGuiCol slot, Glasswork.Color color)
        {
            ImGui.PushStyleColor(slot, color.ToAbgr());
            colorCount++;
        }

        void SetBackground(Window window)
        {
            if (Configuration.UseGlassBackground || native)
                window.Flags |= ImGuiWindowFlags.NoBackground;
            else
                window.Flags &= ~ImGuiWindowFlags.NoBackground;
        }
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        if (!autoRotation.IsEnabled)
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
            case "card":
                autoRotation.RequestAstrologianCard();
                break;
            case "toggle":
                if (autoRotation.IsEnabled)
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
        if (!visible && autoRotation.IsEnabled && !statusWindow.IsOpen && !controlWindow.IsOpen)
            autoRotation.Stop("已隱藏最後一個控制視窗，自動循環已停止。");
    }

    private void StartRotation() => StartRotation(false);

    private void StartRotation(bool automatic)
    {
        if (!controlWindow.IsOpen && !floatingControl.IsOpen)
            statusWindow.IsOpen = true;
        autoRotation.Start(Configuration.AreaFor(ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0), automatic);
    }

    private void ToggleMainUi() => statusWindow.Toggle();

    private void ToggleSettingsUi() => settingsWindow.Toggle();
}

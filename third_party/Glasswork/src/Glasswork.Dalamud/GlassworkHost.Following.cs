using System;
using System.Threading;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Config;
using Dalamud.Interface.Colors;
using Glasswork.Game;
using Glasswork.Themes;

namespace Glasswork.Dalamud;

public sealed partial class GlassworkHost
{
    private const uint GameThemeCount = 8;

    private static readonly ImGuiCol[] AccentColors =
    [
        ImGuiCol.CheckMark, ImGuiCol.SliderGrab, ImGuiCol.SliderGrabActive, ImGuiCol.ButtonHovered, ImGuiCol.ButtonActive,
        ImGuiCol.HeaderActive, ImGuiCol.TitleBgActive, ImGuiCol.TabActive, ImGuiCol.ResizeGripActive,
    ];

    private Look chosen;
    private bool followGameTheme;
    private bool followDalamudStyle;
    private bool watchingGameConfig;
    private bool watchingStyle;
    private int restyleAsked;

    /// <summary>
    /// While true, <see cref="Look"/> follows the game's window theme: <see cref="BeginFrame"/> gives it the Look
    /// <see cref="Look.FromGameTheme"/> picks for <see cref="TryGetGameTheme"/>, and again on the first frame after the
    /// player changes the theme, keeping the current Look's <see cref="Look.ReduceTransparency"/>,
    /// <see cref="Look.IncreaseContrast"/> and <see cref="Look.ColorVision"/>. A Look set while following gives those
    /// switches; the colours stay the game theme's. Turning it off leaves the Look as it is.
    /// </summary>
    public bool FollowGameTheme
    {
        get => followGameTheme;
        set
        {
            if (value == followGameTheme)
            {
                return;
            }

            followGameTheme = value;
            if (value)
            {
                WatchGameConfig();
            }

            AskRestyle();
        }
    }

    /// <summary>
    /// While true, the Look takes Dalamud's own style colours: its accent from the most vivid of the style's check mark,
    /// slider grab, active button, header, title and tab colours (<see cref="AccentPalette.TryMostVivid"/>; a style of
    /// greys keeps the Look's accent) through <see cref="Look.WithAccent"/>, and its statuses from Dalamud's info,
    /// success, warning and error colours through
    /// <see cref="Look.WithStatusColors"/>, again on the first frame after the player changes Dalamud's style. It applies
    /// on top of the Look the plugin set, or of the game theme's while <see cref="FollowGameTheme"/> is on, and keeps the
    /// same switches; a Look for a colour vision other than the typical one keeps its own status colours. Turning it off
    /// leaves the Look as it is.
    /// </summary>
    public bool FollowDalamudStyle
    {
        get => followDalamudStyle;
        set
        {
            if (value == followDalamudStyle)
            {
                return;
            }

            followDalamudStyle = value;
            if (value && !watchingStyle)
            {
                uiBuilder.DefaultStyleChanged += AskRestyle;
                watchingStyle = true;
            }

            AskRestyle();
        }
    }

    /// <summary>
    /// Reads the game's window theme from its UI settings (<c>SystemConfigOption.ColorThemeType</c>): the theme the
    /// player last chose, which the game itself applies at the next login. False when Dalamud provides no game config
    /// or the setting holds a value this version does not know.
    /// </summary>
    public bool TryGetGameTheme(out GameTheme theme)
    {
        theme = GameTheme.Dark;
        var config = GameKitServices().Config;
        if (config == null || !config.TryGet(SystemConfigOption.ColorThemeType, out uint value) || value >= GameThemeCount)
        {
            return false;
        }

        theme = (GameTheme)value;
        return true;
    }

    private void SetLook(Look value)
    {
        chosen = value;
        look = value;
        if (followGameTheme || followDalamudStyle)
        {
            Restyle();
        }
    }

    private void RestyleWhenAsked()
    {
        if (Interlocked.Exchange(ref restyleAsked, 0) == 0 || (!followGameTheme && !followDalamudStyle))
        {
            return;
        }

        Restyle();
    }

    private void Restyle()
    {
        var next = followGameTheme && TryGetGameTheme(out var theme) ? Look.FromGameTheme(theme) : chosen.Clone();
        if (followDalamudStyle)
        {
            next = WithDalamudColors(next);
        }

        next.ReduceTransparency = look.ReduceTransparency;
        next.IncreaseContrast = look.IncreaseContrast;
        look = look.ColorVision == ColorVision.Typical ? next : next.ForColorVision(look.ColorVision);
    }

    private static Look WithDalamudColors(Look source)
    {
        var style = ImGui.GetStyle();
        Span<Color> candidates = stackalloc Color[AccentColors.Length];
        for (var index = 0; index < candidates.Length; index++)
        {
            candidates[index] = Color.FromVector4(style.Colors[(int)AccentColors[index]]);
        }

        var accented = AccentPalette.TryMostVivid(candidates, out var accent) ? source.WithAccent(accent) : source;
        return accented.WithStatusColors(
            Color.FromVector4(ImGuiColors.SuccessForeground),
            Color.FromVector4(ImGuiColors.WarningForeground),
            Color.FromVector4(ImGuiColors.ErrorForeground),
            Color.FromVector4(ImGuiColors.InfoForeground));
    }

    private void WatchGameConfig()
    {
        if (watchingGameConfig)
        {
            return;
        }

        var config = GameKitServices().Config;
        if (config == null)
        {
            return;
        }

        config.SystemChanged += OnSystemChanged;
        watchingGameConfig = true;
    }

    private void StopFollowing()
    {
        if (watchingStyle)
        {
            uiBuilder.DefaultStyleChanged -= AskRestyle;
            watchingStyle = false;
        }

        if (watchingGameConfig && gameServices?.Config is { } config)
        {
            config.SystemChanged -= OnSystemChanged;
            watchingGameConfig = false;
        }
    }

    private void OnSystemChanged(object? sender, ConfigChangeEvent change)
    {
        if (change.Option is SystemConfigOption.ColorThemeType)
        {
            AskRestyle();
        }
    }

    private void AskRestyle() => Interlocked.Exchange(ref restyleAsked, 1);
}

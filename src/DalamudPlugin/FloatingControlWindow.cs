using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Glasswork.Dalamud;
using PromeRotation.Rebuilt.Engine;

namespace Xaiver.Dalamud;

internal sealed class FloatingControlWindow : Window
{
    private const string Title = "XaiverRotation";
    private static readonly string VersionLabel = "v" + (typeof(Plugin).Assembly.GetName().Version?.ToString(3) ?? "?");
    private const uint Gold = 0xFF6CA6C5;
    private const uint SoftGold = 0xAA497C9D;
    private const uint Lavender = 0xFFECC6DB;
    private const uint Ink = 0xFFF6EDF2;
    private static readonly string[] Modes = ["自動", "手動", "關閉"];
    private readonly Configuration configuration;
    private readonly CombatAutoRotation rotation;
    private readonly GlassworkHost glasswork;
    private readonly Action<bool> startRotation;
    private readonly Action openSettings;
    private readonly Action hide;
    private float previousScale = 1;

    internal FloatingControlWindow(Configuration configuration, CombatAutoRotation rotation, GlassworkHost glasswork,
        Action<bool> startRotation, Action openSettings, Action hide) : base(Title + "###XaiverFloatingControl")
    {
        this.configuration = configuration;
        this.rotation = rotation;
        this.glasswork = glasswork;
        this.startRotation = startRotation;
        this.openSettings = openSettings;
        this.hide = hide;
        var initial = Measure(configuration.FloatingControlCollapsed, 1, new Vector2(10));
        ApplyConstraints(initial);
        Size = SavedSize(initial, configuration.FloatingControlCollapsed);
        SizeCondition = ImGuiCond.Once;
        Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove |
                ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoBackground;
        UpdateResizeFlag();
    }

    public override void Draw()
    {
        if ((Flags & ImGuiWindowFlags.NoBackground) != 0)
            XaiverWindowSurface.DrawGlass(glasswork, 0.87f);

        var collapsed = configuration.FloatingControlCollapsed;
        var padding = ImGui.GetStyle().WindowPadding;
        var layout = Measure(collapsed, glasswork.Scale, padding);
        ApplyConstraints(layout);
        if (Math.Abs(previousScale - layout.Scale) > .001f)
        {
            previousScale = layout.Scale;
            ImGui.SetWindowSize(SavedSize(layout, collapsed), ImGuiCond.Always);
        }
        else if (!configuration.FloatingControlLocked && !ImGui.IsMouseDown(ImGuiMouseButton.Left) && !collapsed)
            SaveExpandedSize(layout);
        DrawFrame(layout);

        var top = ImGui.GetCursorPosY() + layout.EdgeClearance;
        ImGui.SetCursorPosY(top);
        DrawHeader(collapsed, layout);
        if (!collapsed && IsOpen && !configuration.FloatingControlCollapsed)
        {
            ImGui.SetCursorPosY(layout.RailTop(top + layout.HeaderHeight, ImGui.GetWindowSize().Y, padding.Y));
            DrawModes(layout);
        }
    }

    private static void DrawFrame(XaiverFloatingLayout layout)
    {
        var scale = layout.Scale;
        var draw = ImGui.GetWindowDrawList();
        var start = ImGui.GetWindowPos();
        var size = ImGui.GetWindowSize();
        var end = start + size;
        var radius = Math.Min(23 * scale, size.Y * .45f);
        draw.AddRectFilled(start + new Vector2(2 * scale), end - new Vector2(2 * scale), 0xC3130D14, radius);
        Outline(start + new Vector2(3 * scale), end - new Vector2(3 * scale), Gold, radius, 1.1f * scale);
        Outline(start + new Vector2(7 * scale), end - new Vector2(7 * scale), SoftGold, radius - 4 * scale);
        var middle = start.X + size.X * .5f;
        Ornament(new Vector2(middle, start.Y + 7 * scale), scale, size.X);
        Ornament(new Vector2(middle, end.Y - 7 * scale), scale, size.X);
    }

    private void DrawHeader(bool collapsed, XaiverFloatingLayout layout)
    {
        var scale = layout.Scale;
        var height = layout.HeaderHeight;
        var logo = Math.Min(height, 42 * scale);
        var action = 41 * scale;
        var settings = collapsed ? 0 : 57 * scale;
        var title = layout.AvailableTitleWidth(ImGui.GetContentRegionAvail().X, logo, settings, action, collapsed);
        var view = ImGui.GetWindowDrawList();
        var origin = ImGui.GetCursorScreenPos() + new Vector2(0, (height - logo) * .5f);
        ImGui.Dummy(new Vector2(logo, height));
        var iconCorner = origin + new Vector2(logo);
        view.AddRectFilled(origin, iconCorner, 0xFF241924, 7 * scale);
        if (Plugin.Textures.GetFromManifestResource(typeof(Plugin).Assembly, Plugin.BrandArtworkResource)
                .TryGetWrap(out var icon, out _))
            view.AddImage(icon.Handle, origin + new Vector2(2 * scale), iconCorner - new Vector2(2 * scale),
                Vector2.Zero, Vector2.One, 0xFFFFFFFFu);
        else
            DrawCentered("X", (origin + iconCorner) * .5f, Lavender);
        Outline(origin, iconCorner, Gold, 7 * scale);

        ImGui.SameLine(0, layout.Gap);
        Pill("XaiverRotation##Move", title, height, scale, out var titleCenter);
        var titleWidth = ImGui.CalcTextSize(Title).X;
        var versionWidth = ImGui.CalcTextSize(VersionLabel).X * .78f;
        var titleGap = 7 * scale;
        var titleGroup = titleWidth + versionWidth + titleGap;
        if (titleGroup + 14 * scale <= title)
        {
            DrawCentered(Title, titleCenter - new Vector2((versionWidth + titleGap) * .5f, 0), Ink);
            DrawCentered(VersionLabel, titleCenter + new Vector2((titleWidth + titleGap) * .5f, 0), Gold, .78f);
        }
        else
        {
            DrawCentered(Title, titleCenter - new Vector2(0, 7 * scale), Ink);
            DrawCentered(VersionLabel, titleCenter + new Vector2(0, 8 * scale), Gold, .78f);
        }
        if (!configuration.FloatingControlLocked && ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left))
            ImGui.SetWindowPos(ImGui.GetWindowPos() + ImGui.GetIO().MouseDelta);
        if (ImGui.IsItemHovered())
            Tooltip(configuration.FloatingControlLocked ? $"{rotation.Status}\n位置與大小已鎖定。" :
                $"{rotation.Status}\n拖曳標題可移動；拖曳右下角可縮放。");

        if (!collapsed)
        {
            ImGui.SameLine(0, layout.Gap);
            if (Pill("設定##Settings", settings, height, scale, out var settingsCenter)) openSettings();
            DrawCentered("設定", settingsCenter, Ink);
            if (ImGui.IsItemHovered()) Tooltip("開啟設定；右鍵可隱藏懸浮窗");
            if (ImGui.BeginPopupContextItem("##FloatingSettingsOptions"))
            {
                if (ImGui.MenuItem("隱藏懸浮窗")) hide();
                ImGui.EndPopup();
            }
        }

        ImGui.SameLine(0, layout.Gap);
        if (Pill("##CollapseToggle", action, height, scale, out var collapseCenter))
        {
            if (!collapsed && !configuration.FloatingControlLocked) SaveExpandedSize(layout);
            configuration.FloatingControlCollapsed = !collapsed;
            configuration.Save();
            var next = Measure(!collapsed, scale, ImGui.GetStyle().WindowPadding);
            ApplyConstraints(next);
            ImGui.SetWindowSize(SavedSize(next, !collapsed), ImGuiCond.Always);
        }
        view.AddLine(collapseCenter - new Vector2(5 * scale, 0), collapseCenter + new Vector2(5 * scale, 0), Ink, 1.4f * scale);
        if (collapsed)
            view.AddLine(collapseCenter - new Vector2(0, 5 * scale), collapseCenter + new Vector2(0, 5 * scale), Ink, 1.4f * scale);
        if (ImGui.IsItemHovered()) Tooltip(collapsed ? "展開" : "縮小");
        ImGui.SameLine(0, layout.Gap);
        if (Pill("##FloatingLock", action, height, scale, out var lockCenter))
        {
            configuration.FloatingControlLocked = !configuration.FloatingControlLocked;
            UpdateResizeFlag();
            configuration.Save();
        }
        DrawLock(lockCenter, scale, configuration.FloatingControlLocked);
        if (ImGui.IsItemHovered())
            Tooltip(configuration.FloatingControlLocked ? "解除位置與大小鎖定" : "鎖定位置與大小");
    }

    private void DrawModes(XaiverFloatingLayout layout)
    {
        var scale = layout.Scale;
        var draw = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var height = layout.RailHeight;
        var end = start + new Vector2(width, height);
        draw.AddRectFilled(start, end, 0xE7211423, height * .5f);
        Outline(start, end, Gold, height * .5f, 1.1f * scale);

        var selected = !rotation.IsRunning ? XaiverFloatingMode.Off :
            rotation.AutomaticTargeting ? XaiverFloatingMode.Auto : XaiverFloatingMode.Manual;
        var inset = 4 * scale;
        var cellWidth = Math.Max(1, (width - 2 * inset) / Modes.Length);
        for (var i = 0; i < Modes.Length; ++i)
        {
            if (i > 0) ImGui.SameLine(0, 0);
            else ImGui.SetCursorPosX(ImGui.GetCursorPosX() + inset);
            var min = ImGui.GetCursorScreenPos();
            var max = min + new Vector2(cellWidth, height);
            var mode = (XaiverFloatingMode)i;
            if (ImGui.InvisibleButton(Modes[i] + "##Mode", new Vector2(cellWidth, height)) && mode != selected)
            {
                if (mode == XaiverFloatingMode.Off) rotation.Stop();
                else startRotation(mode == XaiverFloatingMode.Auto);
            }
            var highlight = mode == selected;
            if (highlight || ImGui.IsItemHovered() || ImGui.IsItemFocused())
            {
                var pillMin = min + new Vector2(2 * scale, inset);
                var pillMax = max - new Vector2(2 * scale, inset);
                draw.AddRectFilled(pillMin, pillMax, highlight ? 0xFF6F3D56 : 0x99413244, height * .5f);
                if (highlight)
                {
                    Outline(pillMin - new Vector2(scale), pillMax + new Vector2(scale), 0x887F3CF0, height * .5f, 3 * scale);
                    Outline(pillMin, pillMax, 0xFFF388E9, height * .5f, 1.4f * scale);
                    draw.AddLine(new Vector2(pillMin.X + cellWidth * .26f, pillMax.Y - scale),
                        new Vector2(pillMin.X + cellWidth * .68f, pillMax.Y - scale), 0xAAFAD1FF, scale);
                }
                else if (ImGui.IsItemFocused()) Outline(pillMin, pillMax, Lavender, height * .5f);
            }
            var center = (min + max) * .5f;
            if (mode == XaiverFloatingMode.Off)
            {
                var textWidth = ImGui.CalcTextSize(Modes[i]).X;
                DrawPower(center - new Vector2(textWidth * .5f + 2 * scale, 0), scale, highlight ? Ink : 0xFFD9B7CB);
                center.X += 9 * scale;
            }
            DrawCentered(Modes[i], center, highlight ? Ink : 0xFFD9B7CB);
            if (ImGui.IsItemHovered())
                Tooltip(mode switch
                {
                    XaiverFloatingMode.Auto => "自動選擇目標並施放循環技能。",
                    XaiverFloatingMode.Manual => "對你選取的敵對目標施放循環技能。",
                    _ => "停止自動施放循環技能。",
                });
        }
    }

    private static bool Pill(string id, float width, float height, float scale, out Vector2 center)
    {
        var start = ImGui.GetCursorScreenPos();
        var size = new Vector2(width, height);
        var pressed = ImGui.InvisibleButton(id, size);
        center = start + size * .5f;
        var min = start + new Vector2(0, 4 * scale);
        var max = start + size - new Vector2(0, 4 * scale);
        var radius = (max.Y - min.Y) * .5f;
        ImGui.GetWindowDrawList().AddRectFilled(min, max, ImGui.IsItemActive() ? 0xE7422641 :
            ImGui.IsItemHovered() ? 0xDD372637 : 0xCE281A2A, radius);
        Outline(min, max, ImGui.IsItemFocused() ? Lavender : Gold, radius, scale);
        return pressed;
    }

    private static void Ornament(Vector2 at, float scale, float windowWidth)
    {
        var draw = ImGui.GetWindowDrawList();
        var wing = Math.Min(66 * scale, windowWidth * .18f);
        foreach (var sign in new[] { -1f, 1f })
        {
            var tip = at + new Vector2(sign * wing, 0);
            var shoulder = at + new Vector2(sign * 20 * scale, -3 * scale);
            draw.AddLine(tip, shoulder, Gold, Math.Max(1, scale));
            draw.AddLine(shoulder, at + new Vector2(sign * 6 * scale, 0), Gold, Math.Max(1, scale));
            draw.AddLine(tip, at + new Vector2(sign * 10 * scale, 2 * scale), SoftGold, Math.Max(1, scale));
        }
        Diamond(at, scale);
    }

    private static void DrawPower(Vector2 center, float scale, uint color)
    {
        var draw = ImGui.GetWindowDrawList();
        for (var i = 0; i < 12; i++)
        {
            var a = -MathF.PI / 3 + i * MathF.PI * 5 / 36;
            var b = a + MathF.PI * 5 / 36;
            draw.AddLine(center + 5 * scale * new Vector2(MathF.Cos(a), MathF.Sin(a)),
                center + 5 * scale * new Vector2(MathF.Cos(b), MathF.Sin(b)), color, 1.2f * scale);
        }
        draw.AddLine(center, center - new Vector2(0, 6 * scale), color, 1.2f * scale);
    }

    private static void Diamond(Vector2 at, float scale)
    {
        var draw = ImGui.GetWindowDrawList();
        var x = new Vector2(7 * scale, 0);
        var y = new Vector2(0, 6 * scale);
        draw.AddTriangleFilled(at - x, at - y, at + x, Lavender);
        draw.AddTriangleFilled(at - x, at + x, at + y, 0xFF956791);
        draw.AddLine(at - y, at + y, 0xFFD1A6D2, Math.Max(1, scale));
    }

    private static void DrawLock(Vector2 center, float scale, bool locked)
    {
        var draw = ImGui.GetWindowDrawList();
        var ink = locked ? Lavender : Gold;
        var shackle = center + new Vector2(locked ? 0 : 3 * scale, -3 * scale);
        Outline(shackle - new Vector2(4 * scale, 5 * scale), shackle + new Vector2(4 * scale, 4 * scale),
            ink, 4 * scale, 1.3f * scale);
        var min = center + new Vector2(-6 * scale, -1 * scale);
        var max = center + new Vector2(6 * scale, 8 * scale);
        draw.AddRectFilled(min, max, 0xFF2C1B2A, 2 * scale);
        Outline(min, max, ink, 2 * scale, 1.3f * scale);
        draw.AddCircleFilled(center + new Vector2(0, 3 * scale), 1.2f * scale, ink);
    }

    private static void DrawCentered(string text, Vector2 center, uint color, float fontScale = 1)
    {
        var measured = ImGui.CalcTextSize(text) * fontScale;
        ImGui.GetWindowDrawList().AddText(ImGui.GetFont(), ImGui.GetFontSize() * fontScale,
            center - measured * .5f, color, text.AsSpan());
    }

    private static void Outline(Vector2 min, Vector2 max, uint color, float radius, float thickness = 1) =>
        ImGui.GetWindowDrawList().AddRect(min, max, color, Math.Max(0, radius), ImDrawFlags.RoundCornersAll,
            Math.Max(1, thickness));

    private void UpdateResizeFlag()
    {
        if (configuration.FloatingControlLocked) Flags |= ImGuiWindowFlags.NoResize;
        else Flags &= ~ImGuiWindowFlags.NoResize;
    }

    private XaiverFloatingLayout Measure(bool collapsed, float scale, Vector2 padding)
    {
        var look = glasswork.Look;
        return XaiverFloatingLayout.Measure(collapsed, scale, padding.X, padding.Y,
            Plugin.UsesNativeGlass ? look.ControlHeightSmall : 27, look.ControlHeight, look.MinHit);
    }

    private void ApplyConstraints(XaiverFloatingLayout layout) =>
        SizeConstraints = new WindowSizeConstraints { MinimumSize = layout.Minimum, MaximumSize = layout.Maximum };

    private Vector2 SavedSize(XaiverFloatingLayout layout, bool collapsed) =>
        collapsed ? layout.Default : layout.Clamp(new Vector2(
            configuration.FloatingExpandedWidth * layout.Scale, configuration.FloatingExpandedHeight * layout.Scale));

    private void SaveExpandedSize(XaiverFloatingLayout layout)
    {
        var pixels = layout.Clamp(ImGui.GetWindowSize());
        var size = pixels / layout.Scale;
        if (Math.Abs(configuration.FloatingExpandedWidth - size.X) < 1 &&
            Math.Abs(configuration.FloatingExpandedHeight - size.Y) < 1)
            return;
        configuration.FloatingExpandedWidth = size.X;
        configuration.FloatingExpandedHeight = size.Y;
        configuration.Save();
    }

    private static void Tooltip(string text)
    {
        ImGui.BeginTooltip();
        ImGui.TextUnformatted(text);
        ImGui.EndTooltip();
    }
}

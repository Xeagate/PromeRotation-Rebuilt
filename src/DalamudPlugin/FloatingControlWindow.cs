using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Glasswork.Dalamud;
using Glasswork.Glass;
using PromeRotation.Rebuilt.Engine;

namespace Xaiver.Dalamud;

internal sealed class FloatingControlWindow : Window
{
    private const string Title = "XaiverRotation";
    private static readonly string VersionLabel = "v" + (typeof(Plugin).Assembly.GetName().Version?.ToString(3) ?? "?");
    private uint Gold => Palette(0xFF6CA6C5, glasswork.Look.Separator, .9f);
    private uint SoftGold => Palette(0xAA497C9D, glasswork.Look.Separator, .52f);
    private uint Lavender => Palette(0xFFECC6DB, glasswork.Look.Accent, .94f);
    private uint Ink => Palette(0xFFF6EDF2, glasswork.Look.Label, 1f);
    private uint MutedInk => Palette(0xFFD9B7CB, glasswork.Look.SecondaryLabel, 1f);
    private bool Ornate => !configuration.FloatingFollowTheme ||
        AppearanceCatalog.FamilyOf(glasswork.Look.Name) == AppearanceCatalog.Amethyst;

    private uint Palette(uint legacy, Glasswork.Color color, float alpha) =>
        configuration.FloatingFollowTheme ? color.WithAlpha(alpha).ToAbgr() : legacy;

    private Glasswork.Color Tint(uint legacy, Glasswork.Color color) =>
        configuration.FloatingFollowTheme ? color : Glasswork.Color.FromHex(legacy);
    private static readonly string[] Modes = ["自動", "手動", "關閉"];
    private readonly Configuration configuration;
    private readonly CombatAutoRotation rotation;
    private readonly GlassworkHost glasswork;
    private readonly Action<bool> startRotation;
    private readonly Action openSettings;
    private readonly Action hide;
    private float previousScale = 1;
    private XaiverFloatingDrag drag;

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
        Flags = ImGuiWindowFlags.NoTitleBar |
                ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoBackground;
        UpdateInteractionFlags();
    }

    public override void Draw()
    {
        var locked = configuration.FloatingControlLocked;
        if (drag.Update(ImGui.GetMousePos(), ImGui.IsMouseDown(ImGuiMouseButton.Left), locked) is { } position)
            ImGui.SetWindowPos(position, ImGuiCond.Always);

        var collapsed = configuration.FloatingControlCollapsed;
        var padding = ImGui.GetStyle().WindowPadding;
        var layout = Measure(collapsed, glasswork.Scale, padding);
        ApplyConstraints(layout);
        var actual = ImGui.GetWindowSize();
        var clamped = layout.Clamp(actual);
        if (Math.Abs(previousScale - layout.Scale) > .001f)
        {
            previousScale = layout.Scale;
            ImGui.SetWindowSize(SavedSize(layout, collapsed), ImGuiCond.Always);
        }
        else if (Vector2.DistanceSquared(actual, clamped) > 1)
            ImGui.SetWindowSize(clamped, ImGuiCond.Always);
        else if (!locked && !ImGui.IsMouseDown(ImGuiMouseButton.Left) && !collapsed)
            SaveExpandedSize(layout);

        var shell = GlassMaterial.Tinted(Tint(0x170E19, glasswork.Look.Background), .54f)
            .WithAmount(.43f).Scaled(layout.Scale);
        glasswork.Glass.DrawWindowBackground(in shell, 24 * layout.Scale);
        DrawFrame(layout, glasswork.Glass.CanRecord());

        var left = ImGui.GetCursorPosX();
        var top = ImGui.GetCursorPosY() + layout.ContentTopInset(ImGui.GetWindowSize().Y);
        ImGui.SetCursorPosY(top);
        var railTop = collapsed ? top : layout.RailTop(top + layout.HeaderHeight);
        var (headerGlass, railGlass) = DrawLiquidControls(collapsed, layout, railTop - top);
        if (collapsed)
        {
            DrawCompactRow(layout, headerGlass, railGlass);
            return;
        }

        DrawExpandedHeader(layout, headerGlass);
        if (IsOpen && !configuration.FloatingControlCollapsed)
        {
            ImGui.SetCursorPos(new Vector2(left, railTop));
            DrawModes(layout, railGlass, ImGui.GetContentRegionAvail().X, expanded: true);
        }
    }

    private (bool Header, bool Rail) DrawLiquidControls(bool collapsed, XaiverFloatingLayout layout, float railOffset)
    {
        var scale = layout.Scale;
        var origin = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var action = layout.ActionWidth;
        var yInset = collapsed ? 4 * scale : layout.ExpandedCommandInset;
        var pillHeight = Math.Max(1, layout.HeaderHeight - 2 * yInset);
        var cursor = origin + new Vector2(0, yInset);
        Span<GlassShape> shapes = stackalloc GlassShape[4];
        var count = 0;
        if (collapsed)
        {
            AddPill(shapes, ref count, ref cursor, layout.CompactIconWidth, pillHeight, layout.Gap);
            cursor.X += layout.AvailableCompactRailWidth(width) + layout.Gap;
            AddPill(shapes, ref count, ref cursor, action, pillHeight, layout.Gap);
            AddPill(shapes, ref count, ref cursor, action, pillHeight, layout.Gap);
        }
        else
        {
            var (brand, command) = layout.ExpandedHeader(width);
            cursor.X += brand + layout.Gap;
            AddPill(shapes, ref count, ref cursor, 3 * command, pillHeight, 0);
        }

        var glass = GlassMaterial.Tinted(Tint(0x322039, glasswork.Look.SecondaryBackground), .34f).WithAmount(.37f);
        glass.Depth *= .62f;
        glass.Bezel *= .55f;
        glass.EdgeLineStrength *= 1.15f;
        glass = glass.Scaled(scale);
        var draw = ImGui.GetWindowDrawList();
        using var group = glasswork.Glass.Group();
        var header = glasswork.Glass.TryDraw(draw, shapes[..count], in glass);
        var railLeft = collapsed ? layout.CompactIconWidth + layout.Gap : 0;
        var railWidth = collapsed ? layout.AvailableCompactRailWidth(width) : width;
        var rail = GlassShape.FromRect(origin + new Vector2(railLeft, railOffset),
            new Vector2(railWidth, layout.RailHeight), layout.RailHeight * .5f);
        return (header, glasswork.Glass.TryDraw(draw, in rail, in glass));
    }

    private static void AddPill(Span<GlassShape> shapes, ref int count, ref Vector2 cursor, float width, float height, float gap)
    {
        shapes[count++] = GlassShape.FromRect(cursor, new Vector2(width, height), height * .5f);
        cursor.X += width + gap;
    }

    private void DrawFrame(XaiverFloatingLayout layout, bool glass)
    {
        var scale = layout.Scale;
        var draw = ImGui.GetWindowDrawList();
        var start = ImGui.GetWindowPos();
        var size = ImGui.GetWindowSize();
        var end = start + size;
        var radius = Math.Min(23 * scale, size.Y * .45f);
        draw.AddRectFilled(start + new Vector2(2 * scale), end - new Vector2(2 * scale), Palette(glass ? 0x78130D14u : 0xF5130D14u, glasswork.Look.Background, glass ? .44f : .95f), radius);
        Outline(start + new Vector2(3 * scale), end - new Vector2(3 * scale), Gold, radius, 1.1f * scale);
        Outline(start + new Vector2(7 * scale), end - new Vector2(7 * scale), SoftGold, radius - 4 * scale);
        var middle = start.X + size.X * .5f;
        if (Ornate)
        {
            Ornament(new Vector2(middle, start.Y + 7 * scale), scale, size.X);
            Ornament(new Vector2(middle, end.Y - 7 * scale), scale, size.X);
        }
    }

    private void DrawCompactRow(XaiverFloatingLayout layout, bool headerGlass, bool railGlass)
    {
        var railWidth = layout.AvailableCompactRailWidth(ImGui.GetContentRegionAvail().X);
        if (DrawCompactIcon(layout, headerGlass) || !IsOpen) return;

        ImGui.SameLine(0, layout.Gap);
        DrawModes(layout, railGlass, railWidth);
        // The last mode's hit rect ends at the inside edge of the rail.
        ImGui.SameLine(0, layout.Gap + layout.ModeRailInset);
        DrawCollapseToggle(layout, headerGlass, collapsed: true);
        ImGui.SameLine(0, layout.Gap);
        DrawLockToggle(layout, headerGlass);
    }

    private bool DrawCompactIcon(XaiverFloatingLayout layout, bool glass)
    {
        var scale = layout.Scale;
        var clicked = Pill("##CompactExpand", layout.CompactIconWidth, layout.HeaderHeight, scale, glass, out var center);
        CaptureHeaderDrag();
        DrawArtwork(center, Math.Min(27 * scale, layout.HeaderHeight - 8 * scale));
        if (ImGui.IsItemHovered())
            Tooltip(configuration.FloatingControlLocked ? "點擊圖示展開；右鍵可開啟設定。" :
                "點擊圖示展開；也可拖曳移動，或按右鍵開啟設定。");
        DrawHeaderMenu();
        if (!clicked || drag.WasDragged) return false;
        SetCollapsed(false, layout);
        return true;
    }

    private void DrawExpandedHeader(XaiverFloatingLayout layout, bool glass)
    {
        var scale = layout.Scale;
        var (brand, command) = layout.ExpandedHeader(ImGui.GetContentRegionAvail().X);
        var start = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("XaiverRotation##Move", new Vector2(brand, layout.HeaderHeight));
        CaptureHeaderDrag();

        var middle = start.Y + layout.HeaderHeight * .5f;
        var side = layout.ExpandedArtworkSide;
        DrawArtwork(new Vector2(start.X + side * .5f, middle), side);
        var textOffset = side + 6 * scale;
        var textX = start.X + textOffset;
        var textWidth = brand - textOffset - 2 * scale;
        var titleScale = Math.Min(FitLabel(Title, textWidth, 1.04f), layout.HeaderHeight * .47f / ImGui.GetFontSize());
        DrawLeft(Title, new Vector2(textX, middle - layout.HeaderHeight * .24f), Ink, titleScale);
        var mode = rotation.SelectedMode is XaiverFloatingMode.Auto ? Modes[0]
            : rotation.SelectedMode is XaiverFloatingMode.Manual ? Modes[1] : Modes[2];
        var modeText = "目前：" + mode;
        DrawLeft(modeText, new Vector2(textX, middle + layout.HeaderHeight * .24f), MutedInk,
            Math.Min(FitLabel(modeText, textWidth, .86f), layout.HeaderHeight * .43f / ImGui.GetFontSize()));
        if (ImGui.IsItemHovered())
            Tooltip(configuration.FloatingControlLocked ? $"{Title} {VersionLabel}\n{rotation.Status}\n位置與大小已鎖定。" :
                $"{Title} {VersionLabel}\n{rotation.Status}\n拖曳標題可移動；可拖曳右下角縮放。");
        DrawHeaderMenu();

        ImGui.SameLine(0, layout.Gap);
        DrawCommandGroup(layout, glass, command);
    }

    private void DrawCommandGroup(XaiverFloatingLayout layout, bool glass, float commandWidth)
    {
        var scale = layout.Scale;
        var start = ImGui.GetCursorScreenPos();
        var draw = ImGui.GetWindowDrawList();
        var inset = layout.ExpandedCommandInset;
        var min = start + new Vector2(0, inset);
        var max = start + new Vector2(3 * commandWidth, layout.HeaderHeight - inset);
        var radius = (max.Y - min.Y) * .5f;
        draw.AddRectFilled(min, max, Palette(glass ? 0x6C281A2Au : 0xEF281A2Au,
            glasswork.Look.SecondaryBackground, glass ? .45f : .94f), radius);
        Outline(min, max, Gold, radius, scale);
        for (var i = 0; i < 3; i++)
        {
            if (i > 0)
            {
                ImGui.SameLine(0, 0);
                var x = start.X + i * commandWidth;
                draw.AddLine(new Vector2(x, min.Y + 6 * scale), new Vector2(x, max.Y - 6 * scale), SoftGold, scale);
            }

            var size = new Vector2(commandWidth, layout.HeaderHeight);
            var at = ImGui.GetCursorScreenPos();
            ImGui.PushID(i);
            var clicked = ImGui.InvisibleButton("##FloatingCommand", size);
            ImGui.PopID();
            var hovered = ImGui.IsItemHovered() || ImGui.IsItemFocused();
            var center = at + size * .5f;
            if (hovered)
            {
                draw.AddRectFilled(at + new Vector2(3 * scale, 7 * scale), at + size - new Vector2(3 * scale, 7 * scale),
                    Palette(0x8848384Bu, glasswork.Look.TertiaryBackground, .85f), 6 * scale);
                Tooltip(i == 0 ? "設定（右鍵可鎖定位置）" : i == 1 ? "縮小" : "關閉懸浮窗");
            }
            var ink = Ink;
            if (i == 0)
            {
                DrawGear(center, scale, ink);
                DrawHeaderMenu("##FloatingCommandOptions");
                if (clicked) openSettings();
            }
            else if (i == 1)
            {
                draw.AddTriangleFilled(center + new Vector2(-5 * scale, -2.5f * scale),
                    center + new Vector2(5 * scale, -2.5f * scale), center + new Vector2(0, 3.5f * scale), ink);
                if (clicked) SetCollapsed(true, layout);
            }
            else
            {
                var offset = new Vector2(6 * scale);
                var other = new Vector2(offset.X, -offset.Y);
                draw.AddLine(center - offset, center + offset, ink, 2.1f * scale);
                draw.AddLine(center - other, center + other, ink, 2.1f * scale);
                if (clicked) hide();
            }
        }
    }

    private static void DrawGear(Vector2 center, float scale, uint ink)
    {
        var draw = ImGui.GetWindowDrawList();
        draw.AddCircle(center, 5.6f * scale, ink, 24, 3.2f * scale);
        for (var i = 0; i < 8; i++)
        {
            var angle = i * MathF.PI / 4;
            var ray = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * scale;
            draw.AddLine(center + ray * 5.8f, center + ray * 8.5f, ink, 3.4f * scale);
        }
    }

    private void DrawCollapseToggle(XaiverFloatingLayout layout, bool glass, bool collapsed)
    {
        var scale = layout.Scale;
        if (Pill("##CollapseToggle", layout.ActionWidth, layout.HeaderHeight, scale, glass, out var center))
            SetCollapsed(!collapsed, layout);
        var draw = ImGui.GetWindowDrawList();
        var stroke = 5 * layout.CompactUtilityGlyphScale;
        draw.AddLine(center - new Vector2(stroke, 0), center + new Vector2(stroke, 0), Ink, 1.4f * scale);
        if (collapsed)
            draw.AddLine(center - new Vector2(0, stroke), center + new Vector2(0, stroke), Ink, 1.4f * scale);
        if (ImGui.IsItemHovered()) Tooltip(collapsed ? "展開" : "縮小");
    }

    private void DrawLockToggle(XaiverFloatingLayout layout, bool glass)
    {
        var scale = layout.Scale;
        if (Pill("##FloatingLock", layout.ActionWidth, layout.HeaderHeight, scale, glass, out var lockCenter))
        {
            ToggleLock();
        }
        DrawLock(lockCenter, layout.CompactUtilityGlyphScale, configuration.FloatingControlLocked);
        if (ImGui.IsItemHovered())
            Tooltip(configuration.FloatingControlLocked ? "解除位置與大小鎖定" : "鎖定位置與大小");
    }

    private void DrawHeaderMenu(string id = "##FloatingHeaderOptions")
    {
        if (!ImGui.BeginPopupContextItem(id)) return;
        if (ImGui.MenuItem("開啟設定")) openSettings();
        if (ImGui.MenuItem(configuration.FloatingControlLocked ? "解除位置與大小鎖定" : "鎖定位置與大小")) ToggleLock();
        if (ImGui.MenuItem("隱藏懸浮窗")) hide();
        ImGui.EndPopup();
    }

    private void ToggleLock()
    {
        configuration.FloatingControlLocked = !configuration.FloatingControlLocked;
        UpdateInteractionFlags();
        configuration.Save();
    }

    private void SetCollapsed(bool collapsed, XaiverFloatingLayout layout)
    {
        if (collapsed && !configuration.FloatingControlLocked) SaveExpandedSize(layout);
        configuration.FloatingControlCollapsed = collapsed;
        configuration.Save();
        var next = Measure(collapsed, layout.Scale, ImGui.GetStyle().WindowPadding);
        ApplyConstraints(next);
        ImGui.SetWindowSize(SavedSize(next, collapsed), ImGuiCond.Always);
    }

    private void DrawArtwork(Vector2 center, float side)
    {
        var radius = new Vector2(side * .5f);
        if (Plugin.Textures.GetFromManifestResource(typeof(Plugin).Assembly, Plugin.BrandArtworkResource)
                .TryGetWrap(out var icon, out _))
            ImGui.GetWindowDrawList().AddImage(icon.Handle, center - radius, center + radius,
                Vector2.Zero, Vector2.One, 0xFFFFFFFFu);
        else
            DrawCentered("X", center, Lavender);
    }

    private void DrawModes(XaiverFloatingLayout layout, bool glass, float width, bool expanded = false)
    {
        var scale = layout.Scale;
        var draw = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        var height = layout.RailHeight;
        var end = start + new Vector2(width, height);
        draw.AddRectFilled(start, end, Palette(glass ? 0x61211423u : 0xF3211423u, glasswork.Look.SecondaryBackground, glass ? .42f : .96f), height * .5f);
        Outline(start, end, Gold, height * .5f, 1.1f * scale);

        var selected = rotation.SelectedMode;
        var inset = layout.ModeRailInset;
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
                var highlightBackground = Glasswork.Color.Lerp(glasswork.Look.TertiaryBackground, glasswork.Look.Accent, .40f);
                var fill = highlight
                    ? Palette(glass ? 0xBB864C73u : 0xFF6F3D56u, highlightBackground, glass ? .84f : 1f)
                    : Palette(0x99413244, glasswork.Look.Fill, .58f);
                draw.AddRectFilled(pillMin, pillMax, fill, height * .5f);
                if (highlight)
                {
                    Outline(pillMin - new Vector2(scale), pillMax + new Vector2(scale), Palette(0x887F3CF0, glasswork.Look.Accent, .43f), height * .5f, 3 * scale);
                    Outline(pillMin, pillMax, Palette(0xFFF388E9, glasswork.Look.Accent, .95f), height * .5f, 1.4f * scale);
                    draw.AddLine(new Vector2(pillMin.X + cellWidth * .26f, pillMax.Y - scale),
                        new Vector2(pillMin.X + cellWidth * .68f, pillMax.Y - scale), Palette(0xAAFAD1FF, glasswork.Look.Label, .63f), scale);
                }
                else if (ImGui.IsItemFocused()) Outline(pillMin, pillMax, Lavender, height * .5f);
            }
            var center = (min + max) * .5f;
            var color = highlight ? Ink : MutedInk;
            var labelScale = FitLabel(Modes[i], cellWidth - 8 * scale, expanded ? 1.04f : 1);
            var textWidth = ImGui.CalcTextSize(Modes[i]).X * labelScale;
            var powerScale = (expanded ? 1.22f : 1) * scale;
            var iconWidth = 12 * powerScale;
            var gap = 6 * scale;
            if (mode == XaiverFloatingMode.Off && cellWidth >= textWidth + iconWidth + gap + 8 * scale)
            {
                DrawPower(center - new Vector2((textWidth + gap) * .5f, 0), powerScale, color);
                center.X += (iconWidth + gap) * .5f;
            }
            DrawCentered(Modes[i], center, color, labelScale);
            if (ImGui.IsItemHovered())
            {
                var help = mode switch
                {
                    XaiverFloatingMode.Auto => "進入 PvE 戰鬥後自動選擇目標並施放循環技能。",
                    XaiverFloatingMode.Manual => "進入 PvE 戰鬥後，對你選取的敵對目標施放循環技能。",
                    _ => "解除預備並停止自動施放循環技能。",
                };
                Tooltip(highlight && mode != XaiverFloatingMode.Off ? $"{rotation.Status}\n{help} 離開戰鬥不會施放。" : help);
            }
        }
    }

    private bool Pill(string id, float width, float height, float scale, bool glass, out Vector2 center)
    {
        var start = ImGui.GetCursorScreenPos();
        var size = new Vector2(width, height);
        var pressed = ImGui.InvisibleButton(id, size);
        center = start + size * .5f;
        var min = start + new Vector2(0, 4 * scale);
        var max = start + size - new Vector2(0, 4 * scale);
        var radius = (max.Y - min.Y) * .5f;
        var fill = glass
            ? ImGui.IsItemActive() ? 0xA8422641u : ImGui.IsItemHovered() ? 0x78372637u : 0x50281A2Au
            : ImGui.IsItemActive() ? 0xF7422641u : ImGui.IsItemHovered() ? 0xF1372637u : 0xED281A2Au;
        var token = ImGui.IsItemActive() || ImGui.IsItemHovered() ? glasswork.Look.TertiaryBackground : glasswork.Look.SecondaryBackground;
        ImGui.GetWindowDrawList().AddRectFilled(min, max, Palette(fill, token, glass ? .40f : .94f), radius);
        Outline(min, max, ImGui.IsItemFocused() ? Lavender : Gold, radius, scale);
        return pressed;
    }

    private void Ornament(Vector2 at, float scale, float windowWidth)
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

    private void Diamond(Vector2 at, float scale)
    {
        var draw = ImGui.GetWindowDrawList();
        var x = new Vector2(7 * scale, 0);
        var y = new Vector2(0, 6 * scale);
        draw.AddTriangleFilled(at - x, at - y, at + x, Lavender);
        draw.AddTriangleFilled(at - x, at + x, at + y, 0xFF956791);
        draw.AddLine(at - y, at + y, 0xFFD1A6D2, Math.Max(1, scale));
    }

    private void DrawLock(Vector2 center, float scale, bool locked)
    {
        var draw = ImGui.GetWindowDrawList();
        var ink = locked ? Lavender : Gold;
        var shackle = center + new Vector2(locked ? 0 : 3 * scale, -3 * scale);
        Outline(shackle - new Vector2(4 * scale, 5 * scale), shackle + new Vector2(4 * scale, 4 * scale),
            ink, 4 * scale, 1.3f * scale);
        var min = center + new Vector2(-6 * scale, -1 * scale);
        var max = center + new Vector2(6 * scale, 8 * scale);
        draw.AddRectFilled(min, max, Palette(0xFF2C1B2A, glasswork.Look.SecondaryBackground, 1f), 2 * scale);
        Outline(min, max, ink, 2 * scale, 1.3f * scale);
        draw.AddCircleFilled(center + new Vector2(0, 3 * scale), 1.2f * scale, ink);
    }

    private static float FitLabel(string text, float width, float preferred = 1) =>
        Math.Min(preferred, Math.Max(.50f, width / Math.Max(1, ImGui.CalcTextSize(text).X)));

    private static void DrawLeft(string text, Vector2 centerLeft, uint color, float fontScale)
    {
        var fontPixels = ImGui.GetFontSize() * fontScale;
        ImGui.GetWindowDrawList().AddText(ImGui.GetFont(), fontPixels,
            centerLeft - new Vector2(0, fontPixels * .5f), color, text.AsSpan());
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

    private void CaptureHeaderDrag()
    {
        if (ImGui.IsItemHovered() && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            drag.Begin(ImGui.GetMousePos(), ImGui.GetWindowPos(), configuration.FloatingControlLocked);
    }

    private void UpdateInteractionFlags()
    {
        const ImGuiWindowFlags lockedFlags = ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize;
        if (configuration.FloatingControlLocked) Flags |= lockedFlags;
        else Flags &= ~lockedFlags;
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

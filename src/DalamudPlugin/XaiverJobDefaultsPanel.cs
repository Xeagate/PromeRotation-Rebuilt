using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using PromeRotation.Rebuilt.Engine;

namespace Xaiver.Dalamud;

internal sealed class XaiverJobDefaultsPanel
{
    private static readonly string[] Roles = ["Tank", "Healer", "Melee", "Physical ranged", "Caster"];
    private static readonly string[] RoleLabels = ["坦克", "治療", "近戰", "遠敏", "法系"];
    private uint selected;

    internal uint SelectedJob => selected;

    internal void Draw(Configuration config, CombatAutoRotation rotation)
    {
        if (selected == 0)
        {
            selected = XaiverRoleLab.Find(Plugin.ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0).Row;
            if (selected == 0) selected = XaiverRoleLab.Jobs[0].Row;
        }

        var columns = ImGui.GetContentRegionAvail().X >= 520 ? 2 : 1;
        if (!ImGui.BeginTable("XaiverJobDefaults", columns, ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.BordersInnerV))
            return;
        try
        {
            if (columns == 2)
            {
                ImGui.TableSetupColumn("職業圖示", ImGuiTableColumnFlags.WidthStretch, 1.7f);
                ImGui.TableSetupColumn("循環預設", ImGuiTableColumnFlags.WidthStretch, 1f);
            }
            ImGui.TableNextColumn();
            ImGui.TextUnformatted("選擇職業");
            ImGui.Separator();
            DrawJobIcons(config);
            ImGui.TableNextColumn();
            DrawPreset(config, rotation);
        }
        finally { ImGui.EndTable(); }
    }

    private void DrawPreset(Configuration config, CombatAutoRotation rotation)
    {
        var entry = XaiverRoleLab.Find(selected);
        ImGui.TextDisabled("目前選取");
        if (Plugin.Textures.TryGetFromGameIcon(new GameIconLookup(62100 + entry.Row), out var selectedTexture) &&
            selectedTexture.TryGetWrap(out var selectedIcon, out _))
        {
            ImGui.Image(selectedIcon.Handle, new Vector2(28));
            ImGui.SameLine();
            ImGui.AlignTextToFramePadding();
        }
        ImGui.TextWrapped($"{UiZhTw.Label(entry.Code)}（{entry.Code}）");
        ImGui.Separator();

        var enabled = config.RotationEnabledFor(selected);
        ImGui.TextUnformatted("PvE 循環預設");
        ImGui.SetNextItemWidth(-1);
        if (ImGui.BeginCombo("##PvEProvider", enabled ? "Xaiver 內建循環" : "未設定"))
        {
            try
            {
                if (ImGui.Selectable("未設定（停用自動循環）", !enabled) && enabled)
                    SetEnabled(config, rotation, false);
                if (ImGui.Selectable("Xaiver 內建循環", enabled) && !enabled)
                    SetEnabled(config, rotation, true);
            }
            finally { ImGui.EndCombo(); }
        }

        ImGui.Spacing();
        ImGui.TextUnformatted("預設目標模式");
        var area = config.AreaFor(selected);
        ImGui.BeginDisabled(!enabled || (rotation.IsRunning && rotation.ActiveJob == selected));
        try
        {
            if (ImGui.BeginTable("##TargetMode", 2, ImGuiTableFlags.SizingStretchSame))
            {
                try
                {
                    ImGui.TableNextColumn();
                    if (DrawModeButton("單體", !area) && area) config.SetAreaFor(selected, false);
                    ImGui.TableNextColumn();
                    if (DrawModeButton("群怪", area) && !area) config.SetAreaFor(selected, true);
                }
                finally { ImGui.EndTable(); }
            }
        }
        finally { ImGui.EndDisabled(); }
        ImGui.TextWrapped("只套用於所選職業；循環仍須手動啟動。");
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextUnformatted("PvP 預設");
        ImGui.TextDisabled("不支援");
    }

    private static bool DrawModeButton(string label, bool selected)
    {
        if (selected) ImGui.PushStyleColor(ImGuiCol.Button, 0xff654787u);
        try { return ImGui.Button(label, new Vector2(-1, 32)); }
        finally { if (selected) ImGui.PopStyleColor(); }
    }

    private void DrawJobIcons(Configuration config)
    {
        if (!ImGui.BeginTable("##JobRoleGrid", 2, ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.BordersInnerH))
            return;
        try
        {
            ImGui.TableSetupColumn("職能", ImGuiTableColumnFlags.WidthFixed, 45f);
            ImGui.TableSetupColumn("職業", ImGuiTableColumnFlags.WidthStretch);
            for (var group = 0; group < Roles.Length; group++)
            {
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGui.AlignTextToFramePadding();
                ImGui.TextUnformatted(RoleLabels[group]);
                ImGui.TableNextColumn();
                DrawRole(group, config);
            }
        }
        finally { ImGui.EndTable(); }
    }

    private void DrawRole(int group, Configuration config)
    {
        const float tile = 62;
        const float height = 38;
        var perRow = Math.Max(1, (int)((ImGui.GetContentRegionAvail().X + ImGui.GetStyle().ItemSpacing.X) /
            (tile + ImGui.GetStyle().ItemSpacing.X)));
        var index = 0;
        foreach (var job in XaiverRoleLab.Jobs)
        {
            if (job.Role != Roles[group]) continue;
            if (index++ % perRow != 0) ImGui.SameLine();
            ImGui.PushID((int)job.Row);
            try
            {
                var chosen = selected == job.Row;
                var enabled = config.RotationEnabledFor(job.Row);
                var hasIcon = Plugin.Textures.TryGetFromGameIcon(new GameIconLookup(62100 + job.Row), out var tex) &&
                    tex.TryGetWrap(out _, out _);
                if (chosen) ImGui.PushStyleColor(ImGuiCol.Button, 0xff654787u);
                var label = hasIcon ? $"     {job.Code}##Job" : $"{(enabled ? job.Code : job.Code + " ×")}##Job";
                if (ImGui.Button(label, new Vector2(tile, height))) selected = job.Row;
                if (chosen) ImGui.PopStyleColor();
                if (hasIcon)
                {
                    // Draw on top without adding a second ImGui item. SameLine then keeps one baseline.
                    var from = ImGui.GetItemRectMin() + new Vector2(5, 8);
                    var to = from + new Vector2(22);
                    if (tex.TryGetWrap(out var icon, out _))
                        ImGui.GetWindowDrawList().AddImage(icon.Handle, from, to, Vector2.Zero, Vector2.One,
                            enabled ? 0xffffffffu : 0x80ffffffu);
                }
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.TextUnformatted($"{UiZhTw.Label(job.Code)}（{job.Code}）・{(enabled ? "已設定" : "未設定")}");
                    ImGui.EndTooltip();
                }
            }
            finally { ImGui.PopID(); }
        }
    }

    private void SetEnabled(Configuration config, CombatAutoRotation rotation, bool enabled)
    {
        config.SetRotationEnabled(selected, enabled);
        if (!enabled && rotation.ActiveJob == selected)
            rotation.Stop("已停用此職業的 PvE 預設，自動循環已停止。");
    }
}

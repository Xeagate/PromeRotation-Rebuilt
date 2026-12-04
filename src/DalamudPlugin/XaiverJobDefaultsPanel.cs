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

        if (!ImGui.BeginTable("XaiverJobDefaults", 2, ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.BordersInnerV))
            return;
        try
        {
            ImGui.TableSetupColumn("職業圖示", ImGuiTableColumnFlags.WidthStretch, 1.45f);
            ImGui.TableSetupColumn("循環預設", ImGuiTableColumnFlags.WidthStretch, 1f);
            ImGui.TableNextColumn();
            DrawJobIcons(config);
            ImGui.TableNextColumn();
            var entry = XaiverRoleLab.Find(selected);
            ImGui.TextWrapped($"{UiZhTw.Label(entry.Code)}（{entry.Code}）");
            var enabled = config.RotationEnabledFor(selected);
            if (ImGui.BeginCombo("PvE 預設", enabled ? "Xaiver 內建循環" : "未設定"))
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

            var area = config.AreaFor(selected);
            ImGui.BeginDisabled(!enabled || (rotation.IsRunning && rotation.ActiveJob == selected));
            if (ImGui.RadioButton("單體##PvEDefault", !area) && area) config.SetAreaFor(selected, false);
            ImGui.SameLine();
            if (ImGui.RadioButton("群怪##PvEDefault", area) && !area) config.SetAreaFor(selected, true);
            ImGui.EndDisabled();
            ImGui.TextWrapped("只套用於所選職業；循環仍須手動啟動。");
            ImGui.Separator();
            ImGui.TextUnformatted("PvP 預設");
            ImGui.TextDisabled("不支援");
        }
        finally { ImGui.EndTable(); }
    }

    private void DrawJobIcons(Configuration config)
    {
        if (ImGui.GetContentRegionAvail().X >= 340 &&
            ImGui.BeginTable("##JobRoleGroups", 2, ImGuiTableFlags.SizingStretchSame))
        {
            try
            {
                ImGui.TableNextColumn();
                DrawRole(0, config);
                DrawRole(1, config);
                DrawRole(2, config);
                ImGui.TableNextColumn();
                DrawRole(3, config);
                DrawRole(4, config);
            }
            finally { ImGui.EndTable(); }
            return;
        }
        for (int group = 0; group < Roles.Length; group++) DrawRole(group, config);
    }

    private void DrawRole(int group, Configuration config)
    {
        ImGui.TextDisabled(RoleLabels[group]);
        var perRow = Math.Max(1, (int)(ImGui.GetContentRegionAvail().X / (42 + ImGui.GetStyle().ItemSpacing.X)));
        var index = 0;
        foreach (var job in XaiverRoleLab.Jobs)
        {
            if (job.Role != Roles[group]) continue;
            if (index++ % perRow != 0) ImGui.SameLine();
            ImGui.PushID((int)job.Row);
            var chosen = selected == job.Row;
            if (chosen) ImGui.PushStyleColor(ImGuiCol.Button, 0xff654787);
            var label = config.RotationEnabledFor(job.Row) ? job.Code : job.Code + " ×";
            var pos = ImGui.GetCursorPos();
            if (ImGui.Button($"{label}##Job", new Vector2(42))) selected = job.Row;
            var hover = ImGui.IsItemHovered();
            if (chosen) ImGui.PopStyleColor();
            var after = ImGui.GetCursorPos();
            if (Plugin.Textures.TryGetFromGameIcon(new GameIconLookup(62100 + job.Row), out var tex) &&
                tex.TryGetWrap(out var wrap, out _))
            {
                var box = ImGui.GetItemRectMin();
                var draw = ImGui.GetWindowDrawList();
                draw.AddRectFilled(box + new Vector2(3), box + new Vector2(39), chosen ? 0xff654787u : 0xff29282cu);
                ImGui.SetCursorPos(pos + new Vector2(5));
                ImGui.Image(wrap.Handle, new Vector2(32));
                ImGui.SetCursorPos(after);
                if (!config.RotationEnabledFor(job.Row))
                    draw.AddRectFilled(box + new Vector2(4), box + new Vector2(38), 0x99000000);
            }
            if (hover)
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted($"{UiZhTw.Label(job.Code)}（{job.Code}）・{(config.RotationEnabledFor(job.Row) ? "已設定" : "未設定")}");
                ImGui.EndTooltip();
            }
            ImGui.PopID();
        }
        ImGui.Spacing();
    }

    private void SetEnabled(Configuration config, CombatAutoRotation rotation, bool enabled)
    {
        config.SetRotationEnabled(selected, enabled);
        if (!enabled && rotation.ActiveJob == selected)
            rotation.Stop("已停用此職業的 PvE 預設，自動循環已停止。");
    }
}

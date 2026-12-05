using Dalamud.Bindings.ImGui;
using XaiverRotation.Engine;

namespace Xaiver.Dalamud;

/// <summary>Standalone simulation UI. No client-state reads or game action submission.</summary>
internal sealed class XaiverPvpPracticePanel
{
    private static readonly string[] ScenarioNames = ["爆發銜接", "承壓保命", "對手交防禦"];
    private readonly List<XaiverPvpPractice.Beat> history = new();
    private int jobIndex, scenario;
    private XaiverPvpPractice? session;

    internal void Draw()
    {
        ImGui.TextWrapped("離線研究模式：只使用虛擬木人、虛構角色和回合，不讀取目前戰況或控制遊戲。回合冷卻、生命變動與接技窗口皆為教學模型，不是遊戲實際數值。");
        var jobs = XaiverPvpCatalog.Jobs;
        var job = jobs[jobIndex];
        if (ImGui.BeginCombo("模擬職業", $"{UiZhTw.Label(job.Code)}（{job.Code}）"))
        {
            try
            {
                for (var i = 0; i < jobs.Count; i++)
                    if (ImGui.Selectable($"{UiZhTw.Label(jobs[i].Code)}（{jobs[i].Code}）", i == jobIndex))
                    {
                        if (i != jobIndex) Reset();
                        jobIndex = i;
                    }
            }
            finally { ImGui.EndCombo(); }
        }
        if (ImGui.Combo("模擬情境", ref scenario, ScenarioNames, ScenarioNames.Length)) Reset();
        session ??= new XaiverPvpPractice(jobs[jobIndex].JobRow, (XaiverPvpExercise)scenario);
        var run = session;
        if (ImGui.Button("重設")) { Reset(); return; }
        ImGui.SameLine();
        if (ImGui.Button("示範一步") && !run.Finished) Remember(run.StepDemo());
        ImGui.SameLine();
        if (ImGui.Button("示範到結束"))
            while (!run.Finished) Remember(run.StepDemo());

        ImGui.TextWrapped($"回合 {run.Time}/{XaiverPvpPractice.Duration} ｜ 生命 {run.Health}% ｜ 木人演練分數 {run.TargetScore}{(run.TargetGuarded ? " ｜ 對手防禦中" : "")}{(run.Incoming ? " ｜ 即將受壓" : "")}");
        if (!run.Finished)
        {
            var suggestion = run.Suggest();
            ImGui.TextWrapped(suggestion is null ? "示範建議：等下一回合" :
                $"示範建議：{DisplayName(suggestion.Move.Name)}｜{suggestion.Why}");
            ImGui.TextDisabled("手動演練：選一個動作，或等待下一回合。");
            foreach (var option in run.Options())
            {
                var kind = option.Move.Kind;
                if (!option.Available) ImGui.BeginDisabled();
                if (ImGui.Button($"{DisplayName(option.Move.Name)}##Practice{kind}"))
                    Remember(run.Play(kind));
                if (!option.Available) ImGui.EndDisabled();
                ImGui.SameLine();
                ImGui.TextWrapped(option.Why);
            }
            if (ImGui.Button("等待一回合")) Remember(run.Wait());
        }
        else ImGui.TextDisabled(run.Health == 0 ? "演練結束：模擬角色生命耗盡。" : "演練結束。可重設重比。");

        if (history.Count > 0 && ImGui.CollapsingHeader("演練紀錄", ImGuiTreeNodeFlags.DefaultOpen))
            for (var i = history.Count - 1; i >= 0; i--)
            {
                var beat = history[i];
                ImGui.TextWrapped($"#{beat.Time + 1} {beat.HealthBefore}%｜{(beat.Action is null ? "等待" : DisplayName(beat.Action))}｜{beat.Why}（+{beat.TargetPoints} 分）");
            }
    }

    private static string DisplayName(string action) => UiZhTw.PvpLabel(action);
    private void Remember(XaiverPvpPractice.Beat? beat) { if (beat is not null) history.Add(beat); }
    private void Reset() { session = null; history.Clear(); }
}

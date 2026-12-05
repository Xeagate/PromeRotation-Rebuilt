namespace XaiverRotation.Engine;

/// <summary>Offline MCH practice decision model. Inputs are fictional exercise state,
/// not live client data; output is a teaching explanation, not an executable action.</summary>
public static class XaiverMchPvpLesson
{
    public enum Phase { Prepare, Burst, Recover }
    public readonly record struct Scenario(bool Guarded, bool UnderPressure, bool Overheated,
        bool AnalysisActive, bool ToolReady, bool WildfireReady);
    public readonly record struct Advice(Phase Phase, string Explanation);

    public static Advice Evaluate(Scenario scenario)
    {
        if (scenario.UnderPressure)
            return new(Phase.Recover, "先處理生存壓力，保留爆發資源。");
        if (scenario.Guarded)
            return new(Phase.Prepare, "對手防禦期間，練習保留重要技能。");
        if (scenario.Overheated && scenario.WildfireReady && !scenario.AnalysisActive)
            return new(Phase.Burst, "觀察過熱與野火窗口的配合。");
        if (scenario.ToolReady)
            return new(Phase.Prepare, "觀察分析與機工工具技能的搭配。");
        return new(Phase.Recover, "等待下一次資源窗口。");
    }
}

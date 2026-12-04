using System;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace Xaiver.Dalamud;

internal sealed class RangedAutoRotation
{
    private readonly RangedLivePreview policy = new();
    private long nextAttempt;
    private bool usedWeave;
    private float lastRemaining;
    public string Status { get; private set; } = "關閉";

    public bool Start(uint job)
    {
        if (!policy.HasStarter(job))
        {
            Status = "無法驗證遠敏職業的起手技能，未啟動。";
            return false;
        }
        nextAttempt = 0;
        usedWeave = false;
        lastRemaining = 0;
        Status = "已啟動遠敏自動循環（預覽）。";
        return true;
    }

    public void Stop(string reason) => Status = reason;

    public unsafe void Update(bool area)
    {
        var now = Environment.TickCount64;
        if (now < nextAttempt)
            return;
        nextAttempt = now + 100;
        var m = ActionManager.Instance();
        if (m == null || m->ActionQueued || !float.IsFinite(m->AnimationLock) || m->AnimationLock > 0)
            return;

        policy.Refresh(area, automatic: true);
        if (policy.GcdWindow || policy.GcdRemaining > lastRemaining + 0.15f)
            usedWeave = false;
        lastRemaining = policy.GcdRemaining;
        if (policy.GcdAction is { } gcd && Submit(m, gcd)) return;
        if (!usedWeave && policy.OffGcdAction is { } weave && Submit(m, weave)) usedWeave = true;
    }

    private unsafe bool Submit(ActionManager* manager, RangedLivePreview.Candidate action)
    {
        if (!Plugin.AllowsSkill(action.Row) || (action.Charged && manager->GetCurrentCharges(action.Row) == 0) ||
            manager->GetActionStatus(ActionType.Action, action.Row, action.Target, !action.Charged) != 0 ||
            !manager->UseAction(ActionType.Action, action.Row, action.Target))
            return false;
        nextAttempt = Environment.TickCount64 + 600;
        Plugin.Trace.Accepted(action.Row, action.Name, Environment.TickCount64);
        Status = $"已送出：{UiZhTw.Label(action.Name)}";
        return true;
    }
}

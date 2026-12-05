namespace XaiverRotation.Engine;

public enum XaiverNextActionStage { Ready, Scheduled }
public readonly record struct XaiverNextActionCandidate(
    uint Row, string Label, ulong Target, long Tick, XaiverNextActionStage Stage);

/// <summary>A read-only report from a real decision or a plan, not a future action executor.</summary>
public sealed class XaiverNextActionHint
{
    private const long Lifetime = 850;
    private XaiverNextActionCandidate? candidate;
    private bool decided;

    public void BeginFrame() => decided = false;

    public void Observe(uint row, string label, ulong target, long now, XaiverNextActionStage stage)
    {
        if (row == 0 || now < 0 || string.IsNullOrWhiteSpace(label)) return;
        if (decided || (stage == XaiverNextActionStage.Scheduled &&
                        Read(now) is { Stage: XaiverNextActionStage.Ready })) return;
        candidate = new(row, label, target, now, stage);
        decided = stage == XaiverNextActionStage.Ready;
    }

    public void Accepted()
    {
        // If the first candidate failed and a fallback was sent, neither is the next action.
        candidate = null;
        decided = true;
    }

    public XaiverNextActionCandidate? Read(long now) =>
        candidate is { } value && now >= value.Tick && now - value.Tick <= Lifetime ? value : null;

    public void Clear()
    {
        candidate = null;
        decided = false;
    }
}

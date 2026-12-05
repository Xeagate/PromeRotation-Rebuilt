namespace XaiverRotation.Engine;

/// <summary>
/// Host-neutral Xaiver rotation surface, independent of client registration.
/// Decisions are semantic only and cannot be submitted as game actions.
/// </summary>
public interface IXaiverSemanticRotation
{
    string Name { get; }
    string Job { get; }
    XaiverSemanticRotationEvaluation Evaluate(XaiverMachinistState state, XaiverMachinistOptions? options = null);
}

public enum XaiverDecisionLane { Gcd, OffGcd }

public sealed record XaiverSemanticDecision(
    XaiverDecisionLane Lane,
    XaiverMachinistIntent Intent,
    bool Selected,
    string Reason);

public sealed record XaiverSemanticRotationEvaluation(
    string Rotation,
    string Job,
    bool UseAoE,
    XaiverMachinistIntent Gcd,
    XaiverMachinistIntent PreparedTool,
    XaiverMachinistIntent FirstOffGcd,
    XaiverMachinistIntent SecondOffGcd,
    IReadOnlyList<XaiverSemanticDecision> Decisions);

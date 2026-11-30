namespace PromeRotation.Rebuilt.Engine;

/// <summary>
/// Host-neutral rotation surface influenced by the documented PromeRotation ACR
/// responsibilities. This is NOT PromeRotation.IRotation or a host registration API.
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

/// <summary>
/// Separate GCD and oGCD semantic output lanes, analogous to documented ACR
/// coordinator responsibilities. The existing planner remains the policy source.
/// No game SDK, action identifier lookup or memory access is performed.
/// </summary>
public sealed class XaiverMachinistSemanticRotation : IXaiverSemanticRotation
{
    private readonly XaiverMachinistPlanner planner = new();

    public string Name => "Xaiver MCH";
    public string Job => "MCH";

    public XaiverSemanticRotationEvaluation Evaluate(
        XaiverMachinistState state, XaiverMachinistOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        var plan = planner.Evaluate(state, options);
        var decisions = Array.AsReadOnly(new[]
        {
            new XaiverSemanticDecision(XaiverDecisionLane.Gcd, plan.GcdIntent,
                plan.GcdIntent != XaiverMachinistIntent.None, plan.GcdReason),
            new XaiverSemanticDecision(XaiverDecisionLane.OffGcd, plan.OgcdIntent,
                plan.OgcdIntent != XaiverMachinistIntent.None, plan.OgcdReason),
            new XaiverSemanticDecision(XaiverDecisionLane.OffGcd, plan.AdditionalOgcdIntent,
                plan.AdditionalOgcdIntent != XaiverMachinistIntent.None, plan.AdditionalOgcdReason)
        });
        return new XaiverSemanticRotationEvaluation(Name, Job, plan.UseAoEMode,
            plan.GcdIntent, plan.PreparedToolIntent, plan.OgcdIntent,
            plan.AdditionalOgcdIntent, decisions);
    }
}

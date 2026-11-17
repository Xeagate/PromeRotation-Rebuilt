namespace PromeRotation.Rebuilt.Engine;

/// <summary>Small deterministic decision unit; resolvers are ordered by priority, highest first.</summary>
public interface IResolver
{
    string Name { get; }
    int Priority { get; }
    bool TryResolve(RotationContext context, out RotationDecision decision);
}

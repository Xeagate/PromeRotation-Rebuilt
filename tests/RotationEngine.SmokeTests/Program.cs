using PromeRotation.Rebuilt.Engine;
using PromeRotation.Rebuilt.Engine.Resolvers;
using PromeRotation.Rebuilt.Simulation;

var snapshot = new CombatSnapshot(
    DateTimeOffset.UnixEpoch, "TEST", true, 0,
    new Dictionary<uint, ActionSnapshot>
    {
        [100] = new(100, true, true, 0, 1, 1, false),
        [200] = new(200, true, false, 0, 0, 1, true)
    }, new HashSet<uint>(), new HashSet<uint>());

var pipeline = new ResolverPipeline(new IResolver[]
{
    new UsableActionResolver("low-priority", 10, 100, "fallback action"),
    new UsableActionResolver("high-priority", 100, 200, "unusable action"),
    new UsableActionResolver("primary", 50, 100, "primary action")
});
var decision = pipeline.Evaluate(new RotationContext(snapshot, new Dictionary<string, bool>()));
if (decision.ActionId != 100 || decision.Resolver != "primary")
    throw new Exception($"Unexpected decision: {decision}");
var clock = new VirtualClock();
clock.Advance(TimeSpan.FromSeconds(2));
if (clock.Now != DateTimeOffset.UnixEpoch.AddSeconds(2))
    throw new Exception("Virtual clock did not advance deterministically.");
Console.WriteLine("PASS: resolver priority, invalid-action filtering, and virtual clock.");

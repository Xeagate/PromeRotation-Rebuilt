using PromeRotation.Rebuilt.Engine;
using PromeRotation.Rebuilt.Engine.Resolvers;
using PromeRotation.Rebuilt.Simulation;
using PromeRotation.Rebuilt.Spatial;
using PromeRotation.Rebuilt.Extensions;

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
var evaluation = pipeline.EvaluateDetailed(new RotationContext(snapshot, new Dictionary<string, bool>()));
var decision = evaluation.Decision;
if (evaluation.Trace.Count != 2 || evaluation.Trace[0].Matched || evaluation.Trace[0].Accepted || !evaluation.Trace[1].Matched || !evaluation.Trace[1].Accepted)
    throw new Exception("Resolver trace did not record the unavailable high-priority action as a non-match.");
if (decision.ActionId != 100 || decision.Resolver != "primary")
    throw new Exception($"Unexpected decision: {decision}");

var clock = new VirtualClock();
clock.Advance(TimeSpan.FromSeconds(2));
if (clock.Now != DateTimeOffset.UnixEpoch.AddSeconds(2))
    throw new Exception("Virtual clock did not advance deterministically.");

var simulationClock = new VirtualClock();
var simulationState = new SimulationState();
simulationState.RegisterAction(new SimulatedActionState(500, 2, 2, TimeSpan.FromSeconds(10)));
var simulator = new SimulationEngine(simulationClock, simulationState);
if (!simulator.TryUseAction(500) || !simulator.TryUseAction(500) || simulator.TryUseAction(500))
    throw new Exception("Action charge consumption did not enforce available charges.");
simulator.AdvanceTo(DateTimeOffset.UnixEpoch.AddSeconds(10));
if (simulationState.Actions[500].CurrentCharges != 1)
    throw new Exception("First action charge did not recover sequentially.");
simulator.AdvanceTo(DateTimeOffset.UnixEpoch.AddSeconds(20));
if (simulationState.Actions[500].CurrentCharges != 2)
    throw new Exception("Second action charge did not recover sequentially.");

var statusClock = new VirtualClock();
var statusState = new SimulationState();
var statusSimulator = new SimulationEngine(statusClock, statusState);
statusSimulator.SetGlobalCooldown(DateTimeOffset.UnixEpoch.AddSeconds(4));
if (statusState.IsGlobalCooldownReady(DateTimeOffset.UnixEpoch.AddSeconds(3)))
    throw new Exception("Global cooldown became ready too early.");
if (!statusState.IsGlobalCooldownReady(DateTimeOffset.UnixEpoch.AddSeconds(4)))
    throw new Exception("Global cooldown did not become ready at its scheduled time.");
statusSimulator.ApplyStatus(900, 1, DateTimeOffset.UnixEpoch.AddSeconds(5));
statusSimulator.AdvanceTo(DateTimeOffset.UnixEpoch.AddSeconds(2));
statusSimulator.ApplyStatus(900, 2, DateTimeOffset.UnixEpoch.AddSeconds(8));
statusSimulator.AdvanceTo(DateTimeOffset.UnixEpoch.AddSeconds(5));
if (!statusState.Statuses.TryGetValue(900, out var refreshed) || refreshed.Stacks != 2)
    throw new Exception("A stale expiration event removed a refreshed status.");
statusSimulator.AdvanceTo(DateTimeOffset.UnixEpoch.AddSeconds(8));
if (statusState.Statuses.ContainsKey(900))
    throw new Exception("Refreshed status did not expire at its latest expiry time.");

var arena = new ArenaBounds(0, 0, 10, 10);
var hazard = new CircleShape(new Vec2(5, 5), 2);
if (!hazard.Contains(new Vec2(5, 5)) || hazard.Contains(new Vec2(1, 1)))
    throw new Exception("Circle geometry containment is incorrect.");
var donut = new DonutShape(new Vec2(5, 5), 1, 3);
if (donut.Contains(new Vec2(5, 5)) || !donut.Contains(new Vec2(7, 5)))
    throw new Exception("Donut geometry containment is incorrect.");
var cone = new ConeShape(new Vec2(0, 0), 0, Math.PI / 4, 5);
if (!cone.Contains(new Vec2(3, 0)) || cone.Contains(new Vec2(0, 3)))
    throw new Exception("Cone geometry containment is incorrect.");
var polygon = new PolygonShape(new[] { new Vec2(1, 1), new Vec2(4, 1), new Vec2(4, 4), new Vec2(1, 4) });
if (!polygon.Contains(new Vec2(2, 2)) || polygon.Contains(new Vec2(5, 5)))
    throw new Exception("Polygon geometry containment is incorrect.");
var safePoint = new SafeZonePlanner().FindBestPoint(arena, new[] { hazard }, 1);
if (safePoint is null || hazard.Contains(safePoint.Position) || !arena.Contains(safePoint.Position))
    throw new Exception("Safe-zone planner did not find a valid point.");
var path = new GridPathPlanner().FindPath(new Vec2(1, 5), new Vec2(9, 5), arena, new[] { hazard }, 1);
if (path is null || path.Count < 2 || path.Any(hazard.Contains))
    throw new Exception("Grid path preview failed to route around a synthetic hazard.");
if (new GridPathPlanner().FindPath(new Vec2(-1, 5), new Vec2(9, 5), arena, Array.Empty<IShape2D>(), 1) is not null)
    throw new Exception("Path planner accepted a start point outside the arena.");

var manifest = new ExtensionManifest(1, "sample.rotation-helper", "Sample Helper", "1.2.3",
    "plugins/Sample.Helper.dll", "MIT", new string('A', 64),
    new[] { "read-combat-snapshot", "read-timeline" }, "https://example.org/source");
if (!ExtensionManifestValidator.Validate(manifest).IsValid)
    throw new Exception("Valid extension manifest was rejected.");
var unsafeManifest = manifest with { EntryAssembly = "../outside.dll", Permissions = new[] { "live-game-control" } };
var unsafeResult = ExtensionManifestValidator.Validate(unsafeManifest);
if (unsafeResult.IsValid || unsafeResult.Errors.Count < 2)
    throw new Exception("Unsafe extension path or permission was accepted.");

Console.WriteLine("PASS: resolver trace, deterministic simulation, spatial geometry/path preview, and extension manifest validation.");

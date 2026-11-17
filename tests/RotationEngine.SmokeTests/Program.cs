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
var evaluation = pipeline.EvaluateDetailed(new RotationContext(snapshot, new Dictionary<string, bool>()));
var decision = evaluation.Decision;
if (evaluation.Trace.Count != 3 || !evaluation.Trace[1].Matched || evaluation.Trace[1].Accepted)
    throw new Exception("Resolver trace did not record the rejected high-priority action.");
if (decision.ActionId != 100 || decision.Resolver != "primary")
    throw new Exception($"Unexpected decision: {decision}");

var clock = new VirtualClock();
clock.Advance(TimeSpan.FromSeconds(2));
if (clock.Now != DateTimeOffset.UnixEpoch.AddSeconds(2))
    throw new Exception("Virtual clock did not advance deterministically.");

var simulationClock = new VirtualClock();
var simulationState = new SimulationState();
simulationState.RegisterAction(new SimulatedActionState(500, 2, 0, TimeSpan.FromSeconds(10)));
var simulator = new SimulationEngine(simulationClock, simulationState);
simulator.BeginActionRecharge(500, DateTimeOffset.UnixEpoch.AddSeconds(5));
simulator.AdvanceTo(DateTimeOffset.UnixEpoch.AddSeconds(5));
if (simulationState.Actions[500].CurrentCharges != 1)
    throw new Exception("First action charge did not recover.");
simulator.AdvanceTo(DateTimeOffset.UnixEpoch.AddSeconds(15));
if (simulationState.Actions[500].CurrentCharges != 2)
    throw new Exception("Second action charge did not recover.");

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

Console.WriteLine("PASS: resolver pipeline, virtual clock, charge recovery, and status refresh/expiry.");

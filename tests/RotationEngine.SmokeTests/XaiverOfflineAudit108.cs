using XaiverRotation.Engine;
using XaiverRotation.Simulation;

namespace XaiverRotation.SmokeTests;

internal static class XaiverOfflineAudit108
{
    private const uint Basic = XaiverSyntheticSnapshots.TestBasicAction;
    private const uint Buff = XaiverSyntheticSnapshots.TestDamageBuff;
    private static CombatSnapshot Snapshot => XaiverSyntheticSnapshots.Create();
    private static XaiverActionRule Rule => new("basic", 10, Basic, "test");
    private static Dictionary<string, bool> Toggles => new();
    private static RotationContext Context => new(Snapshot, Toggles);

    internal static void Run(int? round = null)
    {
        Action[] checks = [InvalidScenario, NullRule, MutableStatuses, Contradiction, EmptyMinimums,
            PaddedJob, NullResolver, NullProposal, FullRecharge, DuplicateSimulationAction];
        if (round is { } n) { RunOne(n); return; }
        for (var i = 1; i <= checks.Length; i++) RunOne(i);
        Console.WriteLine($"PASS: {checks.Length} offline audit regressions.");

        void RunOne(int n)
        {
            try { checks[n - 1](); }
            catch (Exception e) { throw new InvalidOperationException($"AUDIT-108-{n}: {e.Message}", e); }
        }
    }

    private static void Check(bool ok) { if (!ok) throw new Exception("Expected corrected behavior."); }
    private static void Reject<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new Exception($"Expected {typeof(T).Name}.");
    }

    private static void InvalidScenario()
    {
        var rotation = new XaiverPriorityRotation([Rule]);
        var invalid = new XaiverRotationScenario("bad", Snapshot with { GlobalCooldownRemainingSeconds = double.NaN }, Toggles, null);
        var legitimate = new XaiverRotationScenario("idle", Snapshot with { InCombat = false }, Toggles, null);
        Check(!XaiverRotationScenarioRunner.Run(rotation, invalid).Passed &&
              XaiverRotationScenarioRunner.Run(rotation, legitimate).Passed);
    }

    private static void NullRule() =>
        Reject<ArgumentException>(() => new XaiverPriorityRotation([Rule, null!]));

    private static void MutableStatuses()
    {
        var required = new HashSet<uint> { Buff };
        var rotation = new XaiverPriorityRotation([Rule with { RequiredPlayerStatuses = required }]);
        required.Clear();
        Check(rotation.Evaluate(Context) is null);
    }

    private static void Contradiction() =>
        Reject<ArgumentException>(() => new XaiverPriorityRotation([Rule with
        {
            RequiredPlayerStatuses = new HashSet<uint> { Buff },
            ForbiddenPlayerStatuses = new HashSet<uint> { Buff }
        }]));

    private static void EmptyMinimums()
    {
        var rotation = new XaiverPriorityRotation([Rule with
        {
            MinimumResources = new Dictionary<string, double>(),
            MinimumGauge = new Dictionary<string, double>()
        }]);
        Check(rotation.Evaluate(Context)?.ActionId == Basic);
    }

    private static void PaddedJob()
    {
        var snapshot = new XaiverProfileSnapshotDocument(DateTimeOffset.UnixEpoch, " pLd ", true, 0,
            Snapshot.Actions.Values.ToArray(), [], []);
        var result = XaiverProfileDocumentLoader.Load(new(1, " PLD ", "Profile", "1",
            [new("basic", 1, Basic, "test")], [new("case", snapshot, Toggles, Basic)]));
        Check(result is { IsValid: true, Profile.Job: "PLD" } &&
              result.Profile.RegressionScenarios[0].Snapshot.Job == "PLD" &&
              new XaiverAcrRegistry().RegisterProfile(result.Profile)[0].Passed);
    }

    private static void NullResolver() =>
        Reject<ArgumentException>(() => new ResolverPipeline([new SampleResolver("fallback", 1, true,
            new RotationDecision(Basic, "unused", "ready")), null!]));

    private static void NullProposal()
    {
        IResolver[] resolvers =
        [
            new SampleResolver("bad-miss", 3, false, null),
            new SampleResolver("bad-hit", 2, true, null),
            new SampleResolver("fallback", 1, true, new RotationDecision(Basic, "unused", "ready"))
        ];
        var result = new ResolverPipeline(resolvers).EvaluateDetailed(Context);
        Check(result.Decision.ActionId == Basic && result.Trace.Count == 3 &&
              !result.Trace[0].Accepted && !result.Trace[1].Accepted);
    }

    private static void FullRecharge()
    {
        var state = new SimulationState();
        var clock = new VirtualClock();
        var engine = new SimulationEngine(clock, state);
        state.RegisterAction(new(1, 1, 1, TimeSpan.FromSeconds(5)));
        engine.BeginActionRecharge(1, clock.Now.AddSeconds(60));
        Check(engine.PendingEvents == 0 && engine.TryUseAction(1));
        engine.AdvanceTo(clock.Now.AddSeconds(5));
        Check(state.Actions[1].CurrentCharges == 1);
    }

    private static void DuplicateSimulationAction()
    {
        var state = new SimulationState();
        var engine = new SimulationEngine(new VirtualClock(), state);
        state.RegisterAction(new(1, 1, 1, TimeSpan.FromSeconds(5)));
        Check(engine.TryUseAction(1));
        Reject<ArgumentException>(() => state.RegisterAction(new(1, 2, 0, TimeSpan.FromSeconds(30))));
        engine.AdvanceTo(engine.Clock.Now.AddSeconds(5));
        Check(state.Actions[1].MaximumCharges == 1 && state.Actions[1].CurrentCharges == 1);
    }

    private sealed class SampleResolver(string name, int priority, bool matched, RotationDecision? value) : IResolver
    {
        public string Name => name;
        public int Priority => priority;
        public bool TryResolve(RotationContext context, out RotationDecision decision)
        {
            decision = value!;
            return matched;
        }
    }
}

using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverAcrFoundationTests
{
    public static void Run()
    {
        var provenanceSource = new XaiverActionDataSource(
            "synthetic-fixture", "Xaiver synthetic test fixture", "https://example.org/xaiver-fixture",
            "test-only", "synthetic", "MIT test fixture", new string('A', 64), DateTimeOffset.UnixEpoch);
        var provenanceEntry = new XaiverActionDataEntry("PLD", 700001, "Synthetic action", 1, false, "synthetic-fixture");
        if (!XaiverActionDataCatalog.Validate(new[] { provenanceSource }, new[] { provenanceEntry }).IsValid)
            throw new Exception("A complete source-attributed synthetic action record was rejected.");
        if (XaiverActionDataCatalog.Validate(Array.Empty<XaiverActionDataSource>(), new[] { provenanceEntry }).IsValid)
            throw new Exception("An action record without source provenance was accepted.");
        if (XaiverActionDataCatalog.Validate(
            new[] { provenanceSource with { Uri = "http://example.org/insecure" } },
            new[] { provenanceEntry }).IsValid)
            throw new Exception("An insecure HTTP provenance source was accepted.");
        if (XaiverActionDataCatalog.Validate(
            new[] { provenanceSource },
            new[] { provenanceEntry, provenanceEntry }).IsValid)
            throw new Exception("Duplicate job action identifiers were accepted.");

        var registry = new XaiverAcrRegistry();
        if (registry.Jobs.Count != 21 || registry.Jobs.Select(job => job.Id).Distinct(StringComparer.Ordinal).Count() != 21)
            throw new Exception("Xaiver job catalog must contain 21 unique jobs.");
        if (registry.RegisteredRotationCount != 0)
            throw new Exception("The clean-room catalog must not claim unimplemented job rotations.");

        var snapshot = new CombatSnapshot(
            DateTimeOffset.UnixEpoch, "PLD", true, 0,
            new Dictionary<uint, ActionSnapshot>
            {
                [7] = new(7, true, true, 0, 1, 1, false)
            }, new HashSet<uint>(), new HashSet<uint>());
        var context = new RotationContext(snapshot, new Dictionary<string, bool>());
        var unimplemented = registry.Resolve(context);
        if (unimplemented.HasImplementation || unimplemented.Decision is not null)
            throw new Exception("An unimplemented job must not fabricate a rotation decision.");

        registry.Register("pld", _ => new RotationDecision(7, "Xaiver.Test", "Synthetic registry test."));
        var resolved = registry.Resolve(context);
        if (!resolved.HasImplementation || resolved.Decision?.ActionId != 7)
            throw new Exception("Xaiver registry did not resolve the synthetic test profile.");

        var priorityRotation = new XaiverPriorityRotation(new[]
        {
            new XaiverActionRule("burst", 100, 9, "Burst window.", RequiredPlayerStatuses: new HashSet<uint> { 99 }),
            new XaiverActionRule("basic", 10, 7, "Safe fallback.")
        });
        var priorityContext = new RotationContext(snapshot, new Dictionary<string, bool>());
        var priorityEvaluation = priorityRotation.EvaluateDetailed(priorityContext);
        var priorityDecision = priorityEvaluation.Decision;
        if (priorityDecision?.ActionId != 7 || priorityEvaluation.Trace.Count != 2 ||
            priorityEvaluation.Trace[0].Eligible || !priorityEvaluation.Trace[1].Eligible ||
            !priorityEvaluation.Trace[0].Explanation.Contains("status", StringComparison.OrdinalIgnoreCase))
            throw new Exception("Xaiver priority rotation did not trace a failed status predicate and select the fallback.");

        var burstSnapshot = snapshot with
        {
            PlayerStatuses = new HashSet<uint> { 99 },
            Actions = new Dictionary<uint, ActionSnapshot>
            {
                [7] = new(7, true, true, 0, 1, 1, false),
                [9] = new(9, true, true, 0, 1, 1, false)
            }
        };
        var burstContext = new RotationContext(burstSnapshot, new Dictionary<string, bool>());
        if (priorityRotation.Evaluate(burstContext)?.ActionId != 9)
            throw new Exception("Xaiver priority rotation did not select the highest-priority eligible action.");

        var gcdSnapshot = snapshot with
        {
            GlobalCooldownRemainingSeconds = 1,
            Actions = new Dictionary<uint, ActionSnapshot>
            {
                [7] = new(7, true, true, 0, 1, 1, true)
            }
        };
        if (priorityRotation.Evaluate(new RotationContext(gcdSnapshot, new Dictionary<string, bool>())) is not null)
            throw new Exception("Xaiver priority rotation ignored an active GCD for a GCD action.");

        var toggleRotation = new XaiverPriorityRotation(new[]
        {
            new XaiverActionRule("toggle", 1, 7, "Toggle-gated action.",
                RequiredToggles: new Dictionary<string, bool> { ["burst"] = true })
        });
        if (toggleRotation.Evaluate(priorityContext) is not null ||
            toggleRotation.Evaluate(new RotationContext(snapshot, new Dictionary<string, bool> { ["burst"] = true }))?.ActionId != 7)
            throw new Exception("Xaiver priority rotation did not enforce its toggle predicate.");


        var invalidRegistry = new XaiverAcrRegistry();
        invalidRegistry.Register("WAR", _ => new RotationDecision(999, "Xaiver.Invalid", "Must be rejected."));
        var invalidResult = invalidRegistry.Resolve(new RotationContext(
            snapshot with { Job = "WAR" }, new Dictionary<string, bool>()));
        if (!invalidResult.HasImplementation || invalidResult.Decision is not null ||
            !invalidResult.Message.Contains("Rejected", StringComparison.Ordinal))
            throw new Exception("Xaiver registry did not reject an unavailable action returned by a resolver.");

        var gcdBlockedRegistry = new XaiverAcrRegistry();
        gcdBlockedRegistry.Register("PLD", _ => new RotationDecision(7, "Xaiver.GcdTest", "GCD action."));
        var gcdBlockedRegistryResult = gcdBlockedRegistry.Resolve(new RotationContext(
            snapshot with
            {
                GlobalCooldownRemainingSeconds = 1,
                Actions = new Dictionary<uint, ActionSnapshot>
                {
                    [7] = new(7, true, true, 0, 1, 1, true)
                }
            }, new Dictionary<string, bool>()));
        if (gcdBlockedRegistryResult.Decision is not null ||
            !gcdBlockedRegistryResult.Message.Contains("Global cooldown", StringComparison.Ordinal))
            throw new Exception("Xaiver registry did not reject a GCD action while the global cooldown is active.");

        var chargeBlockedRegistry = new XaiverAcrRegistry();
        chargeBlockedRegistry.Register("PLD", _ => new RotationDecision(7, "Xaiver.ChargeTest", "Depleted action."));
        var chargeBlockedRegistryResult = chargeBlockedRegistry.Resolve(new RotationContext(
            snapshot with
            {
                Actions = new Dictionary<uint, ActionSnapshot>
                {
                    [7] = new(7, true, true, 0, 0, 1, false)
                }
            }, new Dictionary<string, bool>()));
        if (chargeBlockedRegistryResult.Decision is not null ||
            !chargeBlockedRegistryResult.Message.Contains("remaining charges", StringComparison.Ordinal))
            throw new Exception("Xaiver registry did not reject an action with no remaining charges.");



        var conditionRotation = new XaiverPriorityRotation(new[]
        {
            new XaiverActionRule("target-mark", 30, XaiverSyntheticSnapshots.TestBurstAction,
                "Target mark present.",
                RequiredTargetStatuses: new HashSet<uint> { XaiverSyntheticSnapshots.TestTargetDebuff },
                ForbiddenPlayerStatuses: new HashSet<uint> { 12345 }),
            new XaiverActionRule("out-of-combat", 20, XaiverSyntheticSnapshots.TestBurstAction,
                "Out of combat utility.", CombatRequirement: XaiverCombatRequirement.OutOfCombat)
        });
        if (conditionRotation.Evaluate(new RotationContext(
            XaiverSyntheticSnapshots.Create(inCombat: true), new Dictionary<string, bool>())) is not null)
            throw new Exception("Xaiver target-status predicate incorrectly matched a missing target status.");
        if (conditionRotation.Evaluate(new RotationContext(
            XaiverSyntheticSnapshots.Create(inCombat: false), new Dictionary<string, bool>()))?.Resolver != "out-of-combat")
            throw new Exception("Xaiver out-of-combat rule did not match outside combat.");
        if (conditionRotation.Evaluate(new RotationContext(
            XaiverSyntheticSnapshots.Create(inCombat: true,
                targetStatuses: new[] { XaiverSyntheticSnapshots.TestTargetDebuff }),
            new Dictionary<string, bool>()))?.Resolver != "target-mark")
            throw new Exception("Xaiver target-status and forbidden-player-status predicates failed.");

        var unknownJobResult = new XaiverAcrRegistry().Resolve(new RotationContext(
            XaiverSyntheticSnapshots.Create(job: "XYZ"), new Dictionary<string, bool>()));
        if (unknownJobResult.HasImplementation || !unknownJobResult.Message.Contains("Unknown", StringComparison.Ordinal))
            throw new Exception("Xaiver registry did not return an explicit unknown-job result.");



        var profileRegistry = new XaiverAcrRegistry();
        var profileRotation = new XaiverPriorityRotation(new[]
        {
            new XaiverActionRule("profile-basic", 1, XaiverSyntheticSnapshots.TestBasicAction, "Profile basic.")
        });
        var profileScenarios = new[]
        {
            new XaiverRotationScenario("profile-basic-ready",
                XaiverSyntheticSnapshots.Create(job: "PLD"), new Dictionary<string, bool>(),
                XaiverSyntheticSnapshots.TestBasicAction)
        };
        var profileResults = profileRegistry.RegisterProfile(new XaiverRotationProfile(
            "pld", "Xaiver Paladin Prototype", "0.1.0", profileRotation, profileScenarios));
        if (profileResults.Count != 1 || !profileResults[0].Passed ||
            profileRegistry.Jobs.Single(job => job.Id == "PLD").Status != XaiverImplementationStatus.Prototype ||
            profileRegistry.RegisteredRotationCount != 1)
            throw new Exception("Xaiver did not register a regression-verified profile as Prototype.");

        var failedProfileRegistry = new XaiverAcrRegistry();
        try
        {
            failedProfileRegistry.RegisterProfile(new XaiverRotationProfile(
                "WAR", "Invalid Warrior Prototype", "0.1.0", profileRotation,
                new[]
                {
                    new XaiverRotationScenario("expected-mismatch",
                        XaiverSyntheticSnapshots.Create(job: "WAR"), new Dictionary<string, bool>(), 123456)
                }));
            throw new Exception("Xaiver registered a profile with a failing regression scenario.");
        }
        catch (InvalidOperationException) { }
        if (failedProfileRegistry.RegisteredRotationCount != 0 ||
            failedProfileRegistry.Jobs.Single(job => job.Id == "WAR").Status != XaiverImplementationStatus.Planned)
            throw new Exception("Xaiver retained a profile after failed regression validation.");

        var scenarioRotation = new XaiverPriorityRotation(new[]
        {
            new XaiverActionRule("synthetic-burst", 100, XaiverSyntheticSnapshots.TestBurstAction,
                "Synthetic burst test.", RequiredPlayerStatuses: new HashSet<uint> { XaiverSyntheticSnapshots.TestDamageBuff },
                MinimumResources: new Dictionary<string, double> { ["primary"] = 50 }),
            new XaiverActionRule("synthetic-basic", 10, XaiverSyntheticSnapshots.TestBasicAction,
                "Synthetic fallback.")
        });
        var scenarios = new[]
        {
            new XaiverRotationScenario("fallback-when-no-buff",
                XaiverSyntheticSnapshots.Create(), new Dictionary<string, bool>(),
                XaiverSyntheticSnapshots.TestBasicAction),
            new XaiverRotationScenario("burst-when-buff-and-resource",
                XaiverSyntheticSnapshots.Create(
                    playerStatuses: new[] { XaiverSyntheticSnapshots.TestDamageBuff }) with
                {
                    Resources = new Dictionary<string, double> { ["primary"] = 70 }
                },
                new Dictionary<string, bool>(), XaiverSyntheticSnapshots.TestBurstAction),
            new XaiverRotationScenario("no-action-when-no-action-is-usable",
                XaiverSyntheticSnapshots.Create(basicActionReady: false, burstActionReady: false),
                new Dictionary<string, bool>(), null)
        };
        var scenarioResults = XaiverRotationScenarioRunner.RunAll(scenarioRotation, scenarios);
        if (scenarioResults.Count != 3 || scenarioResults.Any(result => !result.Passed))
            throw new Exception("Xaiver scenario runner did not pass the synthetic regression suite.");

        var fixture = XaiverSyntheticSnapshots.Create(
            job: "PLD",
            playerStatuses: new[] { XaiverSyntheticSnapshots.TestDamageBuff },
            targetStatuses: new[] { XaiverSyntheticSnapshots.TestTargetDebuff });
        if (XaiverSnapshotValidator.Validate(fixture).Count != 0 ||
            !fixture.PlayerStatuses.Contains(XaiverSyntheticSnapshots.TestDamageBuff) ||
            !fixture.TargetStatuses.Contains(XaiverSyntheticSnapshots.TestTargetDebuff))
            throw new Exception("Xaiver synthetic snapshot fixture did not produce a valid deterministic snapshot.");


        var emptyChargeSnapshot = XaiverSyntheticSnapshots.Create() with
        {
            Actions = new Dictionary<uint, ActionSnapshot>
            {
                [XaiverSyntheticSnapshots.TestBasicAction] =
                    new(XaiverSyntheticSnapshots.TestBasicAction, true, true, 0, 0, 1, true),
                [XaiverSyntheticSnapshots.TestBurstAction] =
                    new(XaiverSyntheticSnapshots.TestBurstAction, true, false, 0, 0, 1, false)
            }
        };
        var emptyChargeEvaluation = new XaiverPriorityRotation(new[]
        {
            new XaiverActionRule("empty-charge", 1, XaiverSyntheticSnapshots.TestBasicAction, "Must not resolve.")
        }).EvaluateDetailed(new RotationContext(emptyChargeSnapshot, new Dictionary<string, bool>()));
        if (emptyChargeEvaluation.Decision is not null ||
            !emptyChargeEvaluation.Trace[0].Explanation.Contains("charges", StringComparison.OrdinalIgnoreCase))
            throw new Exception("Xaiver priority evaluator accepted an action with zero remaining charges.");

        var malformedActions = fixture with
        {
            Actions = new Dictionary<uint, ActionSnapshot>
            {
                [0] = new(0, true, true, 0, 1, 1, false),
                [XaiverSyntheticSnapshots.TestBasicAction] = null!
            }
        };
        if (XaiverActionReadiness.IsReady(malformedActions, 0) ||
            XaiverActionReadiness.IsReady(malformedActions, XaiverSyntheticSnapshots.TestBasicAction) ||
            XaiverActionReadiness.IsReady(fixture with { Actions = null! }, XaiverSyntheticSnapshots.TestBasicAction))
            throw new Exception("Direct action readiness accepted a malformed action entry.");

        var enrichedSnapshot = fixture with
        {
            PlayerHpPercent = 35,
            TargetHpPercent = 20,
            TargetDistance = 2.5,
            Resources = new Dictionary<string, double> { ["primary"] = 60 },
            Gauge = new Dictionary<string, double> { ["combo"] = 2 }
        };
        var enrichedRule = new XaiverPriorityRotation(new[]
        {
            new XaiverActionRule("resource-finisher", 50, XaiverSyntheticSnapshots.TestBurstAction,
                "Synthetic resource and range thresholds passed.",
                PlayerHpAtOrBelowPercent: 40,
                TargetHpAtOrBelowPercent: 25,
                MaximumTargetDistance: 3,
                MinimumResources: new Dictionary<string, double> { ["primary"] = 50 },
                MinimumGauge: new Dictionary<string, double> { ["combo"] = 2 })
        });
        if (enrichedRule.Evaluate(new RotationContext(enrichedSnapshot, new Dictionary<string, bool>()))?.ActionId
            != XaiverSyntheticSnapshots.TestBurstAction)
            throw new Exception("Xaiver HP, range, resource and gauge predicates did not match a valid snapshot.");

        var invalidHealth = fixture with { PlayerHpPercent = 101 };
        if (XaiverSnapshotValidator.Validate(invalidHealth).Count == 0)
            throw new Exception("Xaiver snapshot validator accepted an HP percentage above 100.");

        var invalidCooldown = fixture with { GlobalCooldownRemainingSeconds = double.NaN };
        if (XaiverSnapshotValidator.Validate(invalidCooldown).Count == 0)
            throw new Exception("Xaiver snapshot validator accepted a NaN global cooldown.");
        var invalidCharges = fixture with
        {
            Actions = new Dictionary<uint, ActionSnapshot>
            {
                [XaiverSyntheticSnapshots.TestBasicAction] =
                    new(XaiverSyntheticSnapshots.TestBasicAction, true, true, 0, 2, 1, true)
            }
        };
        if (XaiverSnapshotValidator.Validate(invalidCharges).Count == 0)
            throw new Exception("Xaiver snapshot validator accepted charges above the maximum.");

        var invalidSnapshotRegistry = new XaiverAcrRegistry();
        var invalidSnapshotResult = invalidSnapshotRegistry.Resolve(new RotationContext(
            invalidCooldown, new Dictionary<string, bool>()));
        if (invalidSnapshotResult.HasImplementation || invalidSnapshotResult.Decision is not null ||
            !invalidSnapshotResult.Message.Contains("invalid combat snapshot", StringComparison.Ordinal))
            throw new Exception("Xaiver registry did not reject an invalid snapshot before resolver dispatch.");

        var invalidPriority = new XaiverPriorityRotation(new[]
        {
            new XaiverActionRule("synthetic-basic", 1, XaiverSyntheticSnapshots.TestBasicAction, "Test only.")
        });
        var invalidPriorityEvaluation = invalidPriority.EvaluateDetailed(new RotationContext(
            invalidCooldown, new Dictionary<string, bool>()));
        if (invalidPriorityEvaluation.Decision is not null || invalidPriorityEvaluation.Trace.Count != 1 ||
            !invalidPriorityEvaluation.Trace[0].Explanation.Contains("Invalid snapshot", StringComparison.Ordinal))
            throw new Exception("Xaiver priority evaluator accepted an invalid snapshot or omitted its validation trace.");

        try
        {
            _ = new XaiverPriorityRotation(new[]
            {
                new XaiverActionRule("invalid-threshold", 1, 1, "Invalid.",
                    PlayerHpAtOrBelowPercent: 101)
            });
            throw new Exception("Xaiver priority evaluator accepted an invalid rule threshold.");
        }
        catch (ArgumentOutOfRangeException) { }

        try
        {
            registry.Register("PLD", _ => null);
            throw new Exception("Duplicate job resolver registration was accepted.");
        }
        catch (InvalidOperationException) { }

        try
        {
            registry.Register("NOT_A_JOB", _ => null);
            throw new Exception("Unknown job resolver registration was accepted.");
        }
        catch (ArgumentOutOfRangeException) { }
    }
}

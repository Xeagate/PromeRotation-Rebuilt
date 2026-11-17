using System.Text.Json;
using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverProfileDocumentTests
{
    public static void Run()
    {
        var document = new XaiverProfileDocument(
            XaiverProfileDocumentLoader.CurrentSchemaVersion,
            "PLD",
            "Synthetic Paladin Profile",
            "0.1.0",
            new[]
            {
                new XaiverProfileRuleDocument(
                    "basic", 10, 7, "Synthetic fallback action.",
                    CombatRequirement: XaiverCombatRequirement.InCombat)
            },
            new[]
            {
                new XaiverProfileScenarioDocument(
                    "in-combat-fallback",
                    new XaiverProfileSnapshotDocument(
                        DateTimeOffset.UnixEpoch, "PLD", true, 0,
                        new[] { new ActionSnapshot(7, true, true, 0, 1, 1, false) },
                        Array.Empty<uint>(), Array.Empty<uint>()),
                    new Dictionary<string, bool>(),
                    7)
            });

        var loaded = XaiverProfileDocumentLoader.Load(document);
        if (!loaded.IsValid || loaded.Profile is null ||
            loaded.Profile.Rotation.Evaluate(new RotationContext(
                loaded.Profile.RegressionScenarios[0].Snapshot,
                loaded.Profile.RegressionScenarios[0].Toggles))?.ActionId != 7)
            throw new Exception("A valid independent profile document did not load into a working priority rotation.");

        var registry = new XaiverAcrRegistry();
        var registrationResults = registry.RegisterProfile(loaded.Profile);
        if (registrationResults.Count != 1 || !registrationResults[0].Passed ||
            registry.Jobs.Single(job => job.Id == "PLD").Status != XaiverImplementationStatus.Prototype)
            throw new Exception("A loaded profile did not pass its regression gate and register as Prototype.");

        var jsonOptions = new JsonSerializerOptions();
        jsonOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
        var jsonLoaded = XaiverProfileDocumentLoader.LoadJson(JsonSerializer.Serialize(document, jsonOptions));
        if (!jsonLoaded.IsValid || jsonLoaded.Profile is null ||
            jsonLoaded.Profile.RegressionScenarios.Count != 1)
            throw new Exception("A valid serialized JSON profile did not load successfully.");

        var numericEnumJson = JsonSerializer.Serialize(document, jsonOptions)
            .Replace("\"InCombat\"", "1", StringComparison.Ordinal);
        var numericEnum = XaiverProfileDocumentLoader.LoadJson(numericEnumJson);
        if (numericEnum.IsValid)
            throw new Exception("Profile JSON accepted a numeric enum instead of its documented string value.");

        var wrongSchema = XaiverProfileDocumentLoader.Load(document with { SchemaVersion = 999 });
        if (wrongSchema.IsValid || wrongSchema.Profile is not null ||
            !wrongSchema.Errors.Any(error => error.Contains("schema", StringComparison.OrdinalIgnoreCase)))
            throw new Exception("An unsupported profile schema version was accepted.");

        var wrongJob = XaiverProfileDocumentLoader.Load(document with { Job = "UNKNOWN" });
        if (wrongJob.IsValid || wrongJob.Errors.Count == 0)
            throw new Exception("An unknown job profile was accepted.");

        var duplicateRule = XaiverProfileDocumentLoader.Load(document with
        {
            Rules = new[]
            {
                document.Rules[0],
                document.Rules[0] with { Priority = 1 }
            }
        });
        if (duplicateRule.IsValid)
            throw new Exception("A profile with duplicate rule names was accepted.");

        var missingExpectedAction = XaiverProfileDocumentLoader.Load(document with
        {
            RegressionScenarios = new[]
            {
                document.RegressionScenarios[0] with { ExpectedActionId = 99 }
            }
        });
        if (missingExpectedAction.IsValid)
            throw new Exception("A scenario expecting an absent action was accepted.");

        var duplicateActions = XaiverProfileDocumentLoader.Load(document with
        {
            RegressionScenarios = new[]
            {
                document.RegressionScenarios[0] with
                {
                    Snapshot = document.RegressionScenarios[0].Snapshot with
                    {
                        Actions = new[]
                        {
                            new ActionSnapshot(7, true, true, 0, 1, 1, false),
                            new ActionSnapshot(7, true, true, 0, 1, 1, false)
                        }
                    }
                }
            }
        });
        if (duplicateActions.IsValid)
            throw new Exception("A profile scenario with duplicate action IDs was accepted.");

        var missingStatuses = XaiverProfileDocumentLoader.Load(document with
        {
            RegressionScenarios = new[]
            {
                document.RegressionScenarios[0] with
                {
                    Snapshot = document.RegressionScenarios[0].Snapshot with
                    {
                        PlayerStatuses = null!
                    }
                }
            }
        });
        if (missingStatuses.IsValid)
            throw new Exception("A profile scenario without status collections was accepted.");

        var malformedJson = XaiverProfileDocumentLoader.LoadJson("{ \"SchemaVersion\": 1, ");
        if (malformedJson.IsValid || malformedJson.Errors.Count == 0)
            throw new Exception("Malformed profile JSON did not return a structured validation error.");

        var unknownPropertyJson = JsonSerializer.Serialize(document, jsonOptions)
            .Replace("\"SchemaVersion\"", "\"UnexpectedProperty\": 1, \"SchemaVersion\"", StringComparison.Ordinal);
        var unknownProperty = XaiverProfileDocumentLoader.LoadJson(unknownPropertyJson);
        if (unknownProperty.IsValid)
            throw new Exception("Strict profile JSON loader accepted an unknown property.");
    }
}

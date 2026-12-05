using System.Text.Json;
using System.Text.Json.Serialization;

namespace XaiverRotation.Engine;

/// <summary>
/// Stable, versioned, host-neutral JSON contract for independently authored job
/// profiles. It contains declarative rules and synthetic snapshots only.
/// </summary>
public sealed record XaiverProfileDocument(
    int SchemaVersion,
    string Job,
    string Name,
    string Version,
    IReadOnlyList<XaiverProfileRuleDocument> Rules,
    IReadOnlyList<XaiverProfileScenarioDocument> RegressionScenarios);

public sealed record XaiverProfileRuleDocument(
    string Name,
    int Priority,
    uint ActionId,
    string Reason,
    uint[]? RequiredPlayerStatuses = null,
    uint[]? ForbiddenPlayerStatuses = null,
    uint[]? RequiredTargetStatuses = null,
    uint[]? ForbiddenTargetStatuses = null,
    IReadOnlyDictionary<string, bool>? RequiredToggles = null,
    XaiverCombatRequirement CombatRequirement = XaiverCombatRequirement.InCombat,
    double? PlayerHpAtOrBelowPercent = null,
    double? TargetHpAtOrBelowPercent = null,
    double? MaximumTargetDistance = null,
    IReadOnlyDictionary<string, double>? MinimumResources = null,
    IReadOnlyDictionary<string, double>? MinimumGauge = null);

public sealed record XaiverProfileScenarioDocument(
    string Name,
    XaiverProfileSnapshotDocument Snapshot,
    IReadOnlyDictionary<string, bool>? Toggles,
    uint? ExpectedActionId);

public sealed record XaiverProfileSnapshotDocument(
    DateTimeOffset CapturedAt,
    string Job,
    bool InCombat,
    double GlobalCooldownRemainingSeconds,
    IReadOnlyList<ActionSnapshot> Actions,
    uint[] PlayerStatuses,
    uint[] TargetStatuses,
    double? PlayerHpPercent = null,
    double? TargetHpPercent = null,
    double? TargetDistance = null,
    IReadOnlyDictionary<string, double>? Resources = null,
    IReadOnlyDictionary<string, double>? Gauge = null);

public sealed record XaiverProfileLoadResult(
    bool IsValid,
    XaiverRotationProfile? Profile,
    IReadOnlyList<string> Errors);

/// <summary>
/// Strict JSON loader for Xaiver's own profile format. No external assemblies,
/// code execution, network access, or host API calls are involved.
/// </summary>
public static class XaiverProfileDocumentLoader
{
    public const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public static XaiverProfileLoadResult LoadJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return Invalid("Profile JSON is empty.");

        XaiverProfileDocument? document;
        try
        {
            document = JsonSerializer.Deserialize<XaiverProfileDocument>(json, JsonOptions);
        }
        catch (JsonException exception)
        {
            return Invalid("Profile JSON is invalid: " + exception.Message);
        }
        catch (NotSupportedException exception)
        {
            return Invalid("Profile JSON contains an unsupported value: " + exception.Message);
        }

        if (document is null)
            return Invalid("Profile JSON did not contain a profile document.");

        return Load(document);
    }

    public static XaiverProfileLoadResult Load(XaiverProfileDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var errors = Validate(document);
        if (errors.Count > 0)
            return new XaiverProfileLoadResult(false, null, errors);

        var rules = document.Rules.Select(rule => new XaiverActionRule(
            rule.Name,
            rule.Priority,
            rule.ActionId,
            rule.Reason,
            ToSet(rule.RequiredPlayerStatuses),
            ToSet(rule.ForbiddenPlayerStatuses),
            ToSet(rule.RequiredTargetStatuses),
            ToSet(rule.ForbiddenTargetStatuses),
            rule.RequiredToggles,
            rule.CombatRequirement,
            rule.PlayerHpAtOrBelowPercent,
            rule.TargetHpAtOrBelowPercent,
            rule.MaximumTargetDistance,
            rule.MinimumResources,
            rule.MinimumGauge)).ToArray();

        var scenarios = document.RegressionScenarios.Select(scenario =>
            new XaiverRotationScenario(
                scenario.Name,
                ToSnapshot(scenario.Snapshot),
                scenario.Toggles ?? new Dictionary<string, bool>(),
                scenario.ExpectedActionId)).ToArray();

        var profile = new XaiverRotationProfile(
            document.Job.Trim().ToUpperInvariant(),
            document.Name,
            document.Version,
            new XaiverPriorityRotation(rules),
            scenarios);

        return new XaiverProfileLoadResult(true, profile, Array.Empty<string>());
    }

    public static IReadOnlyList<string> Validate(XaiverProfileDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var errors = new List<string>();

        if (document.SchemaVersion != CurrentSchemaVersion)
            errors.Add($"Unsupported profile schema version {document.SchemaVersion}; expected {CurrentSchemaVersion}.");
        if (!new XaiverAcrRegistry().IsKnownJob(document.Job))
            errors.Add($"Unknown job abbreviation '{document.Job}'.");
        if (string.IsNullOrWhiteSpace(document.Name))
            errors.Add("Profile name is required.");
        if (string.IsNullOrWhiteSpace(document.Version))
            errors.Add("Profile version is required.");
        if (document.Rules is null || document.Rules.Count == 0)
            errors.Add("At least one priority rule is required.");
        if (document.RegressionScenarios is null || document.RegressionScenarios.Count == 0)
            errors.Add("At least one regression scenario is required.");

        if (document.Rules is not null)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rule in document.Rules)
            {
                if (rule is null)
                {
                    errors.Add("Rule collection contains a null entry.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(rule.Name) || !names.Add(rule.Name))
                    errors.Add($"Rule name '{rule.Name}' is empty or duplicated.");
                if (rule.ActionId == 0)
                    errors.Add($"Rule '{rule.Name}' has action ID zero.");
                if (string.IsNullOrWhiteSpace(rule.Reason))
                    errors.Add($"Rule '{rule.Name}' requires an explanation.");
                ValidateStatusArray(rule.RequiredPlayerStatuses, $"Rule '{rule.Name}' required player statuses", errors);
                ValidateStatusArray(rule.ForbiddenPlayerStatuses, $"Rule '{rule.Name}' forbidden player statuses", errors);
                ValidateStatusArray(rule.RequiredTargetStatuses, $"Rule '{rule.Name}' required target statuses", errors);
                ValidateStatusArray(rule.ForbiddenTargetStatuses, $"Rule '{rule.Name}' forbidden target statuses", errors);

                try
                {
                    _ = new XaiverPriorityRotation(new[]
                    {
                        new XaiverActionRule(
                            rule.Name, rule.Priority, rule.ActionId, rule.Reason,
                            ToSet(rule.RequiredPlayerStatuses),
                            ToSet(rule.ForbiddenPlayerStatuses),
                            ToSet(rule.RequiredTargetStatuses),
                            ToSet(rule.ForbiddenTargetStatuses),
                            rule.RequiredToggles, rule.CombatRequirement,
                            rule.PlayerHpAtOrBelowPercent, rule.TargetHpAtOrBelowPercent,
                            rule.MaximumTargetDistance, rule.MinimumResources, rule.MinimumGauge)
                    });
                }
                catch (ArgumentException exception)
                {
                    errors.Add($"Rule '{rule.Name}': {exception.Message}");
                }
            }
        }

        if (document.RegressionScenarios is not null)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var scenario in document.RegressionScenarios)
            {
                if (scenario is null)
                {
                    errors.Add("Scenario collection contains a null entry.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(scenario.Name) || !names.Add(scenario.Name))
                    errors.Add($"Scenario name '{scenario.Name}' is empty or duplicated.");
                if (scenario.Snapshot is null)
                {
                    errors.Add($"Scenario '{scenario.Name}' has no snapshot.");
                    continue;
                }

                if (!string.Equals(scenario.Snapshot.Job?.Trim(), document.Job?.Trim(), StringComparison.OrdinalIgnoreCase))
                    errors.Add($"Scenario '{scenario.Name}' does not match profile job '{document.Job}'.");

                try
                {
                    if (scenario.Snapshot.Actions is null)
                    {
                        errors.Add($"Scenario '{scenario.Name}' has no action collection.");
                        continue;
                    }
                    if (scenario.Snapshot.PlayerStatuses is null || scenario.Snapshot.TargetStatuses is null)
                        errors.Add($"Scenario '{scenario.Name}' must include player and target status collections.");
                    ValidateStatusArray(scenario.Snapshot.PlayerStatuses, $"Scenario '{scenario.Name}' player statuses", errors);
                    ValidateStatusArray(scenario.Snapshot.TargetStatuses, $"Scenario '{scenario.Name}' target statuses", errors);

                    var actionIds = new HashSet<uint>();
                    foreach (var action in scenario.Snapshot.Actions)
                    {
                        if (action is null || action.ActionId == 0 || !actionIds.Add(action.ActionId))
                            errors.Add($"Scenario '{scenario.Name}' contains a null, zero-ID or duplicate action entry.");
                    }

                    var snapshot = ToSnapshot(scenario.Snapshot);
                    var snapshotErrors = XaiverSnapshotValidator.Validate(snapshot);
                    foreach (var error in snapshotErrors)
                        errors.Add($"Scenario '{scenario.Name}': {error}");

                    if (scenario.ExpectedActionId is { } expected &&
                        !snapshot.Actions.ContainsKey(expected))
                        errors.Add($"Scenario '{scenario.Name}' expects action {expected}, which is absent from its snapshot.");
                }
                catch (Exception exception) when (exception is ArgumentException or NullReferenceException)
                {
                    errors.Add($"Scenario '{scenario.Name}' is invalid: {exception.Message}");
                }
            }
        }

        return errors.AsReadOnly();
    }

    private static XaiverProfileLoadResult Invalid(string error) =>
        new(false, null, Array.AsReadOnly(new[] { error }));

    private static void ValidateStatusArray(uint[]? values, string label, ICollection<string> errors)
    {
        if (values is null)
            return;
        if (Array.IndexOf(values, 0u) >= 0)
            errors.Add($"{label} cannot contain status ID zero.");
        if (values.Distinct().Count() != values.Length)
            errors.Add($"{label} cannot contain duplicate status IDs.");
    }

    private static IReadOnlySet<uint>? ToSet(uint[]? values) =>
        values is null ? null : new HashSet<uint>(values);

    private static CombatSnapshot ToSnapshot(XaiverProfileSnapshotDocument snapshot)
    {
        var actions = new Dictionary<uint, ActionSnapshot>();
        foreach (var action in snapshot.Actions ?? Array.Empty<ActionSnapshot>())
        {
            if (action is not null)
                actions.TryAdd(action.ActionId, action);
        }

        return new CombatSnapshot(
            snapshot.CapturedAt,
            snapshot.Job?.Trim().ToUpperInvariant() ?? string.Empty,
            snapshot.InCombat,
            snapshot.GlobalCooldownRemainingSeconds,
            actions,
            new HashSet<uint>(snapshot.PlayerStatuses ?? Array.Empty<uint>()),
            new HashSet<uint>(snapshot.TargetStatuses ?? Array.Empty<uint>()),
            snapshot.PlayerHpPercent,
            snapshot.TargetHpPercent,
            snapshot.TargetDistance,
            snapshot.Resources,
            snapshot.Gauge);
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = false,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            AllowTrailingCommas = false,
            ReadCommentHandling = JsonCommentHandling.Disallow
        };
        options.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
        return options;
    }
}

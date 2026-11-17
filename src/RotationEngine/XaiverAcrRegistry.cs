namespace PromeRotation.Rebuilt.Engine;

/// <summary>Canonical FFXIV job metadata owned by the independent Xaiver project.</summary>
public enum XaiverJobRole { Tank, Healer, Melee, PhysicalRanged, MagicalRanged }

public enum XaiverImplementationStatus { Planned, Prototype, Available }

public sealed record XaiverJobDefinition(
    string Id,
    string Name,
    XaiverJobRole Role,
    XaiverImplementationStatus Status);

public sealed record AcrResolution(
    string Job,
    RotationDecision? Decision,
    bool HasImplementation,
    string Message);

/// <summary>
/// Clean-room job catalog and host-neutral resolver registry.
/// No game client, SDK, memory, network or action-submission dependencies.
/// </summary>
public sealed class XaiverAcrRegistry
{
    private static readonly XaiverJobDefinition[] Definitions =
    [
        new("PLD", "Paladin", XaiverJobRole.Tank, XaiverImplementationStatus.Planned),
        new("WAR", "Warrior", XaiverJobRole.Tank, XaiverImplementationStatus.Planned),
        new("DRK", "Dark Knight", XaiverJobRole.Tank, XaiverImplementationStatus.Planned),
        new("GNB", "Gunbreaker", XaiverJobRole.Tank, XaiverImplementationStatus.Planned),
        new("WHM", "White Mage", XaiverJobRole.Healer, XaiverImplementationStatus.Planned),
        new("SCH", "Scholar", XaiverJobRole.Healer, XaiverImplementationStatus.Planned),
        new("AST", "Astrologian", XaiverJobRole.Healer, XaiverImplementationStatus.Planned),
        new("SGE", "Sage", XaiverJobRole.Healer, XaiverImplementationStatus.Planned),
        new("MNK", "Monk", XaiverJobRole.Melee, XaiverImplementationStatus.Planned),
        new("DRG", "Dragoon", XaiverJobRole.Melee, XaiverImplementationStatus.Planned),
        new("NIN", "Ninja", XaiverJobRole.Melee, XaiverImplementationStatus.Planned),
        new("SAM", "Samurai", XaiverJobRole.Melee, XaiverImplementationStatus.Planned),
        new("RPR", "Reaper", XaiverJobRole.Melee, XaiverImplementationStatus.Planned),
        new("VPR", "Viper", XaiverJobRole.Melee, XaiverImplementationStatus.Planned),
        new("BRD", "Bard", XaiverJobRole.PhysicalRanged, XaiverImplementationStatus.Planned),
        new("MCH", "Machinist", XaiverJobRole.PhysicalRanged, XaiverImplementationStatus.Planned),
        new("DNC", "Dancer", XaiverJobRole.PhysicalRanged, XaiverImplementationStatus.Planned),
        new("BLM", "Black Mage", XaiverJobRole.MagicalRanged, XaiverImplementationStatus.Planned),
        new("SMN", "Summoner", XaiverJobRole.MagicalRanged, XaiverImplementationStatus.Planned),
        new("RDM", "Red Mage", XaiverJobRole.MagicalRanged, XaiverImplementationStatus.Planned),
        new("PCT", "Pictomancer", XaiverJobRole.MagicalRanged, XaiverImplementationStatus.Planned)
    ];

    private readonly Dictionary<string, Func<RotationContext, RotationDecision?>> resolvers =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, XaiverRotationProfile> profiles =
        new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<XaiverJobDefinition> Jobs =>
        Array.AsReadOnly(Definitions.Select(definition =>
            definition with
            {
                Status = profiles.ContainsKey(definition.Id)
                    ? XaiverImplementationStatus.Prototype
                    : XaiverImplementationStatus.Planned
            }).ToArray());

    public IReadOnlyList<XaiverRotationProfile> Profiles =>
        Array.AsReadOnly(profiles.Values.OrderBy(profile => profile.Job, StringComparer.Ordinal).ToArray());

    public int RegisteredRotationCount => resolvers.Count;

    public bool IsKnownJob(string job) =>
        !string.IsNullOrWhiteSpace(job) &&
        Definitions.Any(definition => definition.Id.Equals(job, StringComparison.OrdinalIgnoreCase));

    public void Register(string job, Func<RotationContext, RotationDecision?> resolver)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        var normalizedJob = NormalizeJob(job);
        if (!resolvers.TryAdd(normalizedJob, resolver))
            throw new InvalidOperationException($"A Xaiver resolver is already registered for {normalizedJob}.");
    }

    /// <summary>
    /// Registers a profile only after every named synthetic regression scenario
    /// passes. Passing synthetic tests marks it Prototype, never Available.
    /// </summary>
    public IReadOnlyList<XaiverScenarioResult> RegisterProfile(XaiverRotationProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(profile.Rotation);
        ArgumentNullException.ThrowIfNull(profile.RegressionScenarios);
        if (string.IsNullOrWhiteSpace(profile.Name) || string.IsNullOrWhiteSpace(profile.Version))
            throw new ArgumentException("Profile name and version are required.", nameof(profile));

        var job = NormalizeJob(profile.Job);
        if (profile.RegressionScenarios.Count == 0)
            throw new ArgumentException("A profile must include at least one regression scenario.", nameof(profile));
        if (profile.RegressionScenarios.Any(scenario => scenario is null || scenario.Snapshot is null ||
            !string.Equals(scenario.Snapshot.Job, job, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Every profile scenario must target the profile's job.", nameof(profile));
        if (profiles.ContainsKey(job) || resolvers.ContainsKey(job))
            throw new InvalidOperationException($"A Xaiver resolver is already registered for {job}.");

        var results = XaiverRotationScenarioRunner.RunAll(profile.Rotation, profile.RegressionScenarios);
        var failures = results.Where(result => !result.Passed).ToArray();
        if (failures.Length > 0)
            throw new InvalidOperationException(
                $"Profile {profile.Name} failed regression scenarios: " +
                string.Join(", ", failures.Select(result => result.Name)));

        Register(job, profile.Rotation.Evaluate);
        profiles.Add(job, profile with { Job = job });
        return results;
    }

    public AcrResolution Resolve(RotationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(context.Toggles);
        var snapshotErrors = XaiverSnapshotValidator.Validate(context.Snapshot);
        if (snapshotErrors.Count > 0)
            return new AcrResolution(context.Snapshot?.Job ?? string.Empty, null, false,
                "Rejected invalid combat snapshot: " + string.Join(" ", snapshotErrors));

        var job = context.Snapshot.Job.Trim().ToUpperInvariant();
        if (!IsKnownJob(job))
            return new AcrResolution(job, null, false, $"Unknown FFXIV job abbreviation: {job}.");

        if (!resolvers.TryGetValue(job, out var resolver))
            return new AcrResolution(job, null, false, $"No Xaiver rotation is implemented for {job} yet.");

        var decision = resolver(context);
        if (decision is { Kind: DecisionKind.UseAction } &&
            (!context.Snapshot.Actions.TryGetValue(decision.ActionId, out var action) ||
             !action.IsUnlocked || !action.IsUsable ||
             (action.MaximumCharges > 0 && action.Charges == 0) || action.CooldownRemainingSeconds > 0 ||
             (action.IsGlobalCooldown && context.Snapshot.GlobalCooldownRemainingSeconds > 0)))
        {
            return new AcrResolution(job, null, true,
                "Rejected an unavailable or invalid action returned by the registered resolver.");
        }

        return new AcrResolution(job, decision, true,
            decision is null ? "The registered rotation has no action for this snapshot." : "Resolved by Xaiver.");
    }

    private static string NormalizeJob(string job)
    {
        if (string.IsNullOrWhiteSpace(job))
            throw new ArgumentException("A job abbreviation is required.", nameof(job));

        var normalized = job.Trim().ToUpperInvariant();
        if (!Definitions.Any(definition => definition.Id == normalized))
            throw new ArgumentOutOfRangeException(nameof(job), job, "Unknown FFXIV job abbreviation.");

        return normalized;
    }
}

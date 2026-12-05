namespace XaiverRotation.Engine;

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
        Definitions.Any(definition => definition.Id.Equals(job.Trim(), StringComparison.OrdinalIgnoreCase));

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
            !XaiverActionReadiness.TryGetRejection(context.Snapshot, decision.ActionId, out var rejection))
        {
            return new AcrResolution(job, null, true,
                "Rejected an unavailable or invalid action returned by the registered resolver: " + rejection);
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


/// <summary>Provenance attached to independently maintained game action data.</summary>
public sealed record XaiverActionDataSource(
    string Id,
    string Name,
    string Uri,
    string GamePatch,
    string ClientDistribution,
    string Terms,
    string Sha256,
    DateTimeOffset RetrievedAt);

/// <summary>A job action record; identifiers are never accepted without a source record.</summary>
public sealed record XaiverActionDataEntry(
    string Job,
    uint ActionId,
    string Name,
    int RequiredLevel,
    bool IsGlobalCooldown,
    string SourceId);

public sealed record XaiverActionDataValidationResult(IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;
}

/// <summary>
/// Validates source-attributed action data before it can be used to author a real
/// job profile. This validator deliberately does not provide or guess game IDs.
/// </summary>
public static class XaiverActionDataCatalog
{
    public static XaiverActionDataValidationResult Validate(
        IEnumerable<XaiverActionDataSource> sources,
        IEnumerable<XaiverActionDataEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(entries);
        var errors = new List<string>();
        var sourceList = sources.ToArray();
        var entryList = entries.ToArray();
        var sourceById = new Dictionary<string, XaiverActionDataSource>(StringComparer.Ordinal);

        foreach (var source in sourceList)
        {
            if (source is null)
            {
                errors.Add("Source catalog contains a null entry.");
                continue;
            }

            if (string.IsNullOrWhiteSpace(source.Id) || !sourceById.TryAdd(source.Id, source))
                errors.Add($"Source ID '{source.Id}' is empty or duplicated.");
            if (string.IsNullOrWhiteSpace(source.Name))
                errors.Add($"Source '{source.Id}' requires a name.");
            if (!Uri.TryCreate(source.Uri, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps)
                errors.Add($"Source '{source.Id}' must use an absolute HTTPS URI.");
            if (string.IsNullOrWhiteSpace(source.GamePatch))
                errors.Add($"Source '{source.Id}' requires an explicit game patch.");
            if (string.IsNullOrWhiteSpace(source.ClientDistribution))
                errors.Add($"Source '{source.Id}' requires an explicit client distribution.");
            if (string.IsNullOrWhiteSpace(source.Terms))
                errors.Add($"Source '{source.Id}' requires license/terms metadata.");
            if (source.Sha256 is null || source.Sha256.Length != 64 ||
                !source.Sha256.All(Uri.IsHexDigit))
                errors.Add($"Source '{source.Id}' requires a 64-character SHA-256 digest.");
            if (source.RetrievedAt == default || source.RetrievedAt.Offset != TimeSpan.Zero)
                errors.Add($"Source '{source.Id}' retrieval timestamp must be explicit UTC.");
        }

        var seenActions = new HashSet<(string Job, uint ActionId)>();
        foreach (var entry in entryList)
        {
            if (entry is null)
            {
                errors.Add("Action catalog contains a null entry.");
                continue;
            }

            var normalizedJob = entry.Job?.Trim().ToUpperInvariant() ?? string.Empty;
            if (!new XaiverAcrRegistry().IsKnownJob(normalizedJob))
                errors.Add($"Action {entry.ActionId} references unknown job '{normalizedJob}'.");
            if (entry.ActionId == 0)
                errors.Add("Action ID zero is invalid.");
            if (string.IsNullOrWhiteSpace(entry.Name))
                errors.Add($"Action {entry.ActionId} requires a name.");
            if (entry.RequiredLevel is < 1 or > 100)
                errors.Add($"Action {entry.ActionId} required level must be between 1 and 100.");
            if (!seenActions.Add((normalizedJob, entry.ActionId)))
                errors.Add($"Duplicate action {entry.ActionId} for job '{normalizedJob}'.");
            if (string.IsNullOrWhiteSpace(entry.SourceId) || !sourceById.ContainsKey(entry.SourceId))
                errors.Add($"Action {entry.ActionId} has no matching provenance source.");
        }

        return new XaiverActionDataValidationResult(errors.AsReadOnly());
    }
}

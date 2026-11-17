namespace PromeRotation.Rebuilt.Extensions;

public sealed record ExtensionManifest(
    int SchemaVersion,
    string Id,
    string Name,
    string Version,
    string EntryAssembly,
    string License,
    string Sha256,
    IReadOnlyList<string> Permissions,
    string? SourceUrl = null,
    string? SupportedHostApi = null);

public sealed record ExtensionValidationResult(bool IsValid, IReadOnlyList<string> Errors);

/// <summary>
/// Validates metadata only. This component never loads or executes extension assemblies.
/// </summary>
public static class ExtensionManifestValidator
{
    private static readonly System.Text.RegularExpressions.Regex IdPattern =
        new("^[a-z0-9][a-z0-9.-]*$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    private static readonly System.Text.RegularExpressions.Regex VersionPattern =
        new("^(0|[1-9][0-9]*)\\.(0|[1-9][0-9]*)\\.(0|[1-9][0-9]*)(?:-[0-9A-Za-z.-]+)?(?:\\+[0-9A-Za-z.-]+)?$",
            System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    private static readonly System.Text.RegularExpressions.Regex HashPattern =
        new("^[A-Fa-f0-9]{64}$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    private static readonly HashSet<string> AllowedPermissions = new(StringComparer.Ordinal)
    {
        "read-combat-snapshot",
        "read-timeline",
        "write-local-settings"
    };

    public static ExtensionValidationResult Validate(ExtensionManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        var errors = new List<string>();
        if (manifest.SchemaVersion != 1) errors.Add("Unsupported manifest schema version.");
        if (string.IsNullOrWhiteSpace(manifest.Id) || !IdPattern.IsMatch(manifest.Id))
            errors.Add("Extension id must use lowercase letters, digits, dots or hyphens.");
        if (string.IsNullOrWhiteSpace(manifest.Name)) errors.Add("Extension name is required.");
        if (string.IsNullOrWhiteSpace(manifest.Version) || !VersionPattern.IsMatch(manifest.Version))
            errors.Add("Version must be semantic versioning (major.minor.patch).");
        if (!IsSafeAssemblyPath(manifest.EntryAssembly))
            errors.Add("Entry assembly must be a safe relative .dll path.");
        if (string.IsNullOrWhiteSpace(manifest.License)) errors.Add("License identifier is required.");
        if (string.IsNullOrWhiteSpace(manifest.Sha256) || !HashPattern.IsMatch(manifest.Sha256))
            errors.Add("SHA-256 must contain exactly 64 hexadecimal characters.");
        if (manifest.Permissions is null)
            errors.Add("Permissions list is required.");
        else
            foreach (var permission in manifest.Permissions.Distinct(StringComparer.Ordinal))
                if (!AllowedPermissions.Contains(permission))
                    errors.Add($"Permission is not allowed by the offline manifest policy: {permission}");
        if (manifest.SourceUrl is not null &&
            (!Uri.TryCreate(manifest.SourceUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps))
            errors.Add("Source URL, when supplied, must use HTTPS.");
        return new ExtensionValidationResult(errors.Count == 0, errors.AsReadOnly());
    }

    private static bool IsSafeAssemblyPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || Path.IsPathRooted(path) || path.Contains(':'))
            return false;
        var normalized = path.Replace('\\', '/');
        var segments = normalized.Split('/');
        return normalized.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) &&
            segments.All(segment => segment.Length > 0 && segment != "." && segment != "..");
    }
}

using System.Security.Cryptography;

namespace PromeRotation.Rebuilt.Extensions;

public sealed record ExtensionArtifactVerificationResult(
    bool IsValid,
    IReadOnlyList<string> Errors,
    string? ActualSha256);

/// <summary>
/// Verifies a local extension artifact's declared SHA-256 and an explicit
/// caller-supplied license allow-list. It never loads or executes the assembly.
/// </summary>
public static class ExtensionArtifactVerifier
{
    public static ExtensionArtifactVerificationResult Verify(
        string extensionRoot,
        ExtensionManifest manifest,
        IReadOnlySet<string> compatibleLicenses)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(compatibleLicenses);
        var errors = new List<string>();
        var metadata = ExtensionManifestValidator.Validate(manifest);
        errors.AddRange(metadata.Errors);
        if (string.IsNullOrWhiteSpace(extensionRoot))
        {
            errors.Add("Extension root directory is required.");
            return new(false, errors.AsReadOnly(), null);
        }
        if (string.IsNullOrWhiteSpace(manifest.License) ||
            !compatibleLicenses.Contains(manifest.License))
            errors.Add($"License is not approved by the caller's compatibility policy: {manifest.License}");

        if (!IsSafeRelativeDllPath(manifest.EntryAssembly))
            return new(false, errors.AsReadOnly(), null);

        string root;
        string artifact;
        try
        {
            root = Path.GetFullPath(extensionRoot);
            artifact = Path.GetFullPath(Path.Combine(root, manifest.EntryAssembly.Replace('/', Path.DirectorySeparatorChar)
                .Replace('\\', Path.DirectorySeparatorChar)));
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or NotSupportedException)
        {
            errors.Add($"Artifact path could not be resolved: {exception.Message}");
            return new(false, errors.AsReadOnly(), null);
        }

        var rootPrefix = Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar;
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!artifact.StartsWith(rootPrefix, comparison))
        {
            errors.Add("Resolved artifact path escapes the extension root.");
            return new(false, errors.AsReadOnly(), null);
        }

        try
        {
            if (!Directory.Exists(root))
            {
                errors.Add("Extension root directory does not exist.");
                return new(false, errors.AsReadOnly(), null);
            }
            if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
            {
                errors.Add("Symbolic links and reparse points are not accepted for the extension root.");
                return new(false, errors.AsReadOnly(), null);
            }

            var current = root;
            foreach (var segment in Path.GetRelativePath(root, artifact)
                         .Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
            {
                current = Path.Combine(current, segment);
                if (!File.Exists(current) && !Directory.Exists(current))
                {
                    errors.Add("Declared extension artifact does not exist.");
                    return new(false, errors.AsReadOnly(), null);
                }
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                {
                    errors.Add("Symbolic links and reparse points are not accepted in extension artifact paths.");
                    return new(false, errors.AsReadOnly(), null);
                }
            }

            if (!File.Exists(artifact))
            {
                errors.Add("Declared extension artifact is not a file.");
                return new(false, errors.AsReadOnly(), null);
            }

            using var stream = File.OpenRead(artifact);
            var actualHash = Convert.ToHexString(SHA256.HashData(stream));
            if (!actualHash.Equals(manifest.Sha256, StringComparison.OrdinalIgnoreCase))
                errors.Add("Extension artifact SHA-256 does not match the manifest.");
            return new(errors.Count == 0, errors.AsReadOnly(), actualHash);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
                                           ArgumentException or NotSupportedException)
        {
            errors.Add($"Artifact verification failed: {exception.Message}");
            return new(false, errors.AsReadOnly(), null);
        }
    }

    private static bool IsSafeRelativeDllPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || Path.IsPathRooted(path) || path.Contains(':'))
            return false;
        var normalized = path.Replace('\\', '/');
        var segments = normalized.Split('/');
        return normalized.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) &&
               segments.All(segment => segment.Length > 0 && segment != "." && segment != "..");
    }
}

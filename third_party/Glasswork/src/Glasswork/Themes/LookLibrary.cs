using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Text;

namespace Glasswork.Themes;

/// <summary>
/// Themes as JSON files in one folder: every <c>*.json</c> file read through <see cref="Look.TryFromJson"/>, the
/// Looks that loaded listed by name and the files that did not listed as error lines. <see cref="Refresh"/> rereads
/// only the files whose time or size changed, so calling it when a file watcher reports a change is cheap; it reads
/// the disk and allocates, so never call it per frame. Not thread safe: refresh, read and save from one thread (the
/// framework thread in a plugin).
/// </summary>
public sealed class LookLibrary
{
    private const string Extension = ".json";
    private const string SearchPattern = "*.json";
    private const string TemporarySuffix = ".tmp";
    private const string FallbackStem = "theme";
    private const string ReservedPrefix = "theme-";
    private const char Separator = '-';
    private const char LastControlCharacter = (char)0x1F;
    private const int MaxDerivedNames = 1000;

    private static readonly SearchValues<char> NonPortableCharacters = SearchValues.Create("<>:\"/\\|?*");

    private static readonly string[] ReservedStems =
    [
        "con", "prn", "aux", "nul", "com1", "com2", "com3", "com4", "com5", "com6", "com7", "com8", "com9",
        "lpt1", "lpt2", "lpt3", "lpt4", "lpt5", "lpt6", "lpt7", "lpt8", "lpt9",
    ];

    private readonly List<ThemeFile> files = [];
    private Look[] looks = [];
    private string[] lookFiles = [];
    private string[] errors = [];
    private string? listingError;

    /// <summary>Creates a library over <paramref name="directory"/>, empty until the first <see cref="Refresh"/>; the folder need not exist yet.</summary>
    /// <param name="directory">The folder the themes live in.</param>
    /// <exception cref="ArgumentException"><paramref name="directory"/> is null, empty or white space.</exception>
    public LookLibrary(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        Directory = Path.GetFullPath(directory);
    }

    /// <summary>The folder the themes live in, as a full path.</summary>
    public string Directory { get; }

    /// <summary>How many themes loaded.</summary>
    public int Count => looks.Length;

    /// <summary>
    /// The loaded Look at <paramref name="index"/>, in name order (ignoring case). It is the library's own instance,
    /// replaced when its file changes: clone it before editing it.
    /// </summary>
    /// <param name="index">0 to <see cref="Count"/> minus one.</param>
    public Look this[int index] => looks[index];

    /// <summary>One line per file that did not load, in file name order, naming the file and what was wrong: <c>ember.json: colors.accent: expected #RRGGBB or #RRGGBBAA</c>.</summary>
    public ReadOnlySpan<string> Errors => errors;

    /// <summary>The file name (with its extension, without the folder) the Look at <paramref name="index"/> was read from.</summary>
    /// <param name="index">0 to <see cref="Count"/> minus one.</param>
    public string FileName(int index) => lookFiles[index];

    /// <summary>Finds a loaded Look by its <see cref="Look.Name"/>, ignoring case; the library's own instance, as <see cref="this[int]"/> gives it.</summary>
    /// <param name="name">The Look's name.</param>
    /// <param name="look">The Look, or null when none has that name.</param>
    /// <returns>True when a Look has that name.</returns>
    public bool TryGet(string name, [MaybeNullWhen(false)] out Look look)
    {
        ArgumentNullException.ThrowIfNull(name);
        for (var index = 0; index < looks.Length; index++)
        {
            if (string.Equals(looks[index].Name, name, StringComparison.OrdinalIgnoreCase))
            {
                look = looks[index];
                return true;
            }
        }

        look = null;
        return false;
    }

    /// <summary>
    /// Rescans the folder: reads the <c>*.json</c> files that are new, whose last write time or size changed, or whose
    /// text could not be read last time (another process held them), drops the ones that are gone, and rebuilds the
    /// name order and the error lines. A file that is not a theme, cannot be
    /// read, or names a Look another file (earlier in file name order) already names, becomes an error line. A folder
    /// that does not exist is an empty library.
    /// </summary>
    /// <returns>True when a theme or an error line was added, changed or removed.</returns>
    public bool Refresh()
    {
        var previousError = listingError;
        var paths = ListFiles(out listingError);
        var changed = DropMissing(paths) | !string.Equals(previousError, listingError, StringComparison.Ordinal);
        for (var index = 0; index < paths.Length; index++)
        {
            changed |= Read(paths[index]);
        }

        if (changed)
        {
            Rebuild();
        }

        return changed;
    }

    /// <summary>
    /// Writes <paramref name="look"/>'s JSON (<see cref="Look.ToJson"/>) into the folder, creating it when missing, and
    /// returns the path. Without a <paramref name="fileName"/> the name comes from the Look's name, lower case with
    /// every run of other characters turned into a hyphen ("Ember Glow" saves as <c>ember-glow.json</c>, a name with no
    /// letter or digit as <c>theme.json</c>, a name Windows keeps for a device as <c>theme-con.json</c>). That file is
    /// replaced when it is missing or holds a theme of the same name (ignoring case), so saving a Look again replaces
    /// its file; when it holds another theme (or a file that is not one), as two names that differ only in other
    /// characters ("Ember" and "Ember!") would, the first of <c>ember-2.json</c>, <c>ember-3.json</c> and so on that is
    /// free or holds this name is written instead, and the other theme is kept. A <paramref name="fileName"/> given is
    /// written as given, replacing whatever is there. The file is written beside its final name and moved over it, so a
    /// watcher never reads half a theme. The library lists it after the next <see cref="Refresh"/>.
    /// </summary>
    /// <param name="look">The Look to save.</param>
    /// <param name="fileName">A file name without a folder, <c>.json</c> added when missing; null to derive one from the Look's name.</param>
    /// <returns>The full path written.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="look"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="fileName"/> is empty, names a folder, holds characters a Windows file name cannot hold, or is a name Windows keeps for a device before its first dot (<c>con</c>, <c>nul.json</c>, <c>COM1</c>); checked on every system, so a theme file travels.</exception>
    /// <exception cref="InvalidOperationException">The Look holds a number that is not finite, which a theme cannot hold (see <see cref="Look.ToJson"/>).</exception>
    /// <exception cref="IOException">The file could not be written, or a thousand names derived from the Look's are all taken.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder or the file is not writable.</exception>
    public string Save(Look look, string? fileName = null)
    {
        ArgumentNullException.ThrowIfNull(look);
        var checkedName = fileName is null ? null : CheckedFileName(fileName);
        var json = look.ToJson() + "\n";
        System.IO.Directory.CreateDirectory(Directory);
        var path = Path.Combine(Directory, checkedName ?? FreeFileName(look.Name));
        var temporary = path + TemporarySuffix;
        File.WriteAllText(temporary, json);
        File.Move(temporary, path, true);
        return path;
    }

    /// <summary>The file name <see cref="Save"/> gives a Look named <paramref name="name"/>.</summary>
    internal static string SafeFileName(string name)
    {
        var builder = new StringBuilder(name.Length + Extension.Length);
        var pendingSeparator = false;
        for (var index = 0; index < name.Length; index++)
        {
            var character = name[index];
            if (!char.IsLetterOrDigit(character))
            {
                pendingSeparator = builder.Length > 0;
                continue;
            }

            if (pendingSeparator)
            {
                builder.Append(Separator);
                pendingSeparator = false;
            }

            builder.Append(char.ToLowerInvariant(character));
        }

        var stem = builder.Length == 0 ? FallbackStem : builder.ToString();
        if (Array.IndexOf(ReservedStems, stem) >= 0)
        {
            stem = ReservedPrefix + stem;
        }

        return stem + Extension;
    }

    private static string CheckedFileName(string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        if (Path.GetFileName(fileName) != fileName || !IsPortable(fileName) || fileName.Trim('.').Length == 0)
        {
            throw new ArgumentException($"'{fileName}' is not a plain file name.", nameof(fileName));
        }

        if (IsReservedStem(fileName))
        {
            throw new ArgumentException($"'{fileName}' is a name Windows keeps for a device.", nameof(fileName));
        }

        return fileName.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) ? fileName : fileName + Extension;
    }

    // Windows reads the part before the first dot, trailing spaces dropped, as the device whatever the extension.
    private static bool IsReservedStem(ReadOnlySpan<char> fileName)
    {
        var dot = fileName.IndexOf('.');
        var stem = (dot < 0 ? fileName : fileName[..dot]).TrimEnd(' ');
        for (var index = 0; index < ReservedStems.Length; index++)
        {
            if (stem.Equals(ReservedStems[index], StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private string FreeFileName(string lookName)
    {
        var derived = SafeFileName(lookName);
        var stem = derived[..^Extension.Length];
        for (var suffix = 1; suffix <= MaxDerivedNames; suffix++)
        {
            var candidate = suffix == 1 ? derived : string.Create(CultureInfo.InvariantCulture, $"{stem}{Separator}{suffix}{Extension}");
            var path = Path.Combine(Directory, candidate);
            if (!File.Exists(path) || HoldsLookNamed(path, lookName))
            {
                return candidate;
            }
        }

        throw new IOException($"{derived} and the {MaxDerivedNames - 1} names after it in {Directory} hold other themes.");
    }

    private static bool HoldsLookNamed(string path, string lookName)
    {
        try
        {
            return Look.TryFromJson(File.ReadAllText(path), out var look, out _) && string.Equals(look.Name, lookName, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static bool IsPortable(ReadOnlySpan<char> fileName) =>
        fileName.IndexOfAny(NonPortableCharacters) < 0 && fileName.IndexOfAnyInRange(char.MinValue, LastControlCharacter) < 0;

    private string[] ListFiles(out string? error)
    {
        error = null;
        if (!System.IO.Directory.Exists(Directory))
        {
            return [];
        }

        try
        {
            var paths = System.IO.Directory.GetFiles(Directory, SearchPattern, SearchOption.TopDirectoryOnly);
            var count = 0;
            for (var index = 0; index < paths.Length; index++)
            {
                if (paths[index].EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
                {
                    paths[count] = paths[index];
                    count++;
                }
            }

            return paths[..count];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            error = $"{Path.GetFileName(Directory)}: the folder could not be listed ({exception.Message})";
            return [];
        }
    }

    private bool DropMissing(string[] paths)
    {
        var changed = false;
        for (var index = files.Count - 1; index >= 0; index--)
        {
            if (Array.IndexOf(paths, files[index].Path) >= 0)
            {
                continue;
            }

            files.RemoveAt(index);
            changed = true;
        }

        return changed;
    }

    private bool Read(string path)
    {
        var known = IndexOf(path);
        DateTime written;
        long length;
        try
        {
            var info = new FileInfo(path);
            written = info.LastWriteTimeUtc;
            length = info.Length;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Store(known, new ThemeFile(path, default, -1, null, Unreadable(path, exception), true));
        }

        if (known >= 0 && !files[known].Unread && files[known].Written == written && files[known].Length == length)
        {
            return false;
        }

        return Store(known, Load(path, written, length));
    }

    private bool Store(int known, ThemeFile file)
    {
        if (known < 0)
        {
            files.Add(file);
            return true;
        }

        var changed = files[known] != file;
        files[known] = file;
        return changed;
    }

    private static ThemeFile Load(string path, DateTime written, long length)
    {
        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new ThemeFile(path, written, length, null, Unreadable(path, exception), true);
        }

        return Look.TryFromJson(json, out var look, out var error)
            ? new ThemeFile(path, written, length, look, null, false)
            : new ThemeFile(path, written, length, null, $"{Path.GetFileName(path)}: {error}", false);
    }

    private static string Unreadable(string path, Exception exception) => $"{Path.GetFileName(path)}: could not be read ({exception.Message})";

    private int IndexOf(string path)
    {
        for (var index = 0; index < files.Count; index++)
        {
            if (string.Equals(files[index].Path, path, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }

    private void Rebuild()
    {
        var sorted = files.ToArray();
        Array.Sort(sorted, static (left, right) => string.CompareOrdinal(left.Path, right.Path));
        var loaded = new List<ThemeFile>(sorted.Length);
        var lines = new List<string>();
        if (listingError is not null)
        {
            lines.Add(listingError);
        }

        for (var index = 0; index < sorted.Length; index++)
        {
            var file = sorted[index];
            if (file.Look is null)
            {
                lines.Add(file.Error!);
                continue;
            }

            var taken = Named(loaded, file.Look.Name);
            if (taken >= 0)
            {
                lines.Add($"{Path.GetFileName(file.Path)}: name: \"{file.Look.Name}\" is already the name of {Path.GetFileName(loaded[taken].Path)}");
                continue;
            }

            loaded.Add(file);
        }

        loaded.Sort(static (left, right) => CompareNames(left, right));
        looks = new Look[loaded.Count];
        lookFiles = new string[loaded.Count];
        for (var index = 0; index < loaded.Count; index++)
        {
            looks[index] = loaded[index].Look!;
            lookFiles[index] = Path.GetFileName(loaded[index].Path);
        }

        errors = lines.ToArray();
    }

    private static int Named(List<ThemeFile> loaded, string name)
    {
        for (var index = 0; index < loaded.Count; index++)
        {
            if (string.Equals(loaded[index].Look!.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }

    private static int CompareNames(ThemeFile left, ThemeFile right)
    {
        var byName = string.Compare(left.Look!.Name, right.Look!.Name, StringComparison.OrdinalIgnoreCase);
        return byName != 0 ? byName : string.CompareOrdinal(left.Path, right.Path);
    }

    // Unread marks a file whose text could not be read (locked by another process, say): the next Refresh tries it
    // again whatever its time and size, since releasing a lock changes neither.
    private readonly record struct ThemeFile(string Path, DateTime Written, long Length, Look? Look, string? Error, bool Unread);
}

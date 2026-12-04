using System.Text.Json;
using Xaiver.Dalamud;

var appearances = AppearanceCatalog.Looks;
if (appearances.Count != 28 || appearances.Select(look => look.Name).Distinct(StringComparer.Ordinal).Count() != appearances.Count)
    throw new InvalidOperationException("The Appearance dropdown must offer 28 distinct, named presets.");
if (AppearanceCatalog.Resolve(null) != appearances[0] ||
    AppearanceCatalog.Resolve("missing") != appearances[0] ||
    AppearanceCatalog.Resolve("Neutral") != appearances[0])
    throw new InvalidOperationException("Missing or older configuration must open to Neutral.");
foreach (var appearance in appearances)
{
    var saved = JsonSerializer.Serialize(appearance.Name);
    if (AppearanceCatalog.Resolve(JsonSerializer.Deserialize<string>(saved)) != appearance)
        throw new InvalidOperationException($"Theme {appearance.Name} did not restore by its saved name.");
}
Console.WriteLine($"PASS: {appearances.Count} distinct Appearance presets, default migration, and selection persistence by name.");

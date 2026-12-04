using System.Text.Json;
using PromeRotation.Rebuilt.Engine;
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

var presetLabels = appearances.Select(x => UiZhTw.LookName(x.Name)).ToArray();
if (presetLabels.Distinct(StringComparer.Ordinal).Count() != 28 ||
    appearances.Zip(presetLabels).Any(pair => pair.First.Name == pair.Second))
    throw new InvalidOperationException($"A theme lost its Traditional Chinese label: {string.Join(", ", appearances.Zip(presetLabels).Where(p => p.First.Name == p.Second).Select(p => p.First.Name))}.");
var terms = XaiverRoleLab.Jobs.Select(x => x.Code)
    .Concat(Enum.GetNames<XaiverMachinistIntent>())
    .Concat(Enum.GetNames<XaiverDecisionLane>())
    .Concat(Enum.GetNames<XaiverTankIntent>())
    .Concat(Enum.GetNames<XaiverHealerIntent>())
    .Concat(Enum.GetNames<XaiverMeleeIntent>())
    .Concat(Enum.GetNames<XaiverCasterIntent>());
var ranges = UiZhTw.FontRanges();
foreach (var term in terms)
{
    var label = UiZhTw.Label(term);
    if (term == label || label.Any(ch => !ranges.Any(r => ch >= r.FirstCodePoint && ch < r.FirstCodePoint + r.Length)))
        throw new InvalidOperationException($"Missing Traditional Chinese text or font glyphs for {term}.");
}
Console.WriteLine("PASS: Traditional Chinese theme, all job labels, action labels and font glyph ranges.");

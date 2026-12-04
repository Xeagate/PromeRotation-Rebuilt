using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.Json;

namespace Glasswork;

/// <summary>
/// Reads a Dalamud style string as Dalamud's style editor copies one: <c>DS1</c> and the base64 of the gzipped JSON of
/// its style model, whose rounding fields are named <c>c</c> (windows), <c>g</c> (child windows), <c>i</c> (popups),
/// <c>k</c> (frames) and <c>u</c> (grabs), <c>d</c> the window border size, and <c>col</c> the ImGui colours by name,
/// each an object of <c>X</c>, <c>Y</c>, <c>Z</c> and <c>W</c>.
/// </summary>
internal static class DalamudStyleReader
{
    public const string Prefix = "DS1";

    /// <summary>The style colours a Dalamud style's accent is read from, the most vivid winning.</summary>
    public static readonly string[] AccentColorNames =
        ["CheckMark", "SliderGrab", "SliderGrabActive", "ButtonHovered", "ButtonActive", "HeaderActive", "TitleBgActive", "TabActive", "ResizeGripActive"];

    public static DalamudStyle Read(string text)
    {
        var trimmed = text.AsSpan().Trim();
        if (!trimmed.StartsWith(Prefix, StringComparison.Ordinal))
        {
            throw new FormatException("expected a Dalamud style string, which starts with DS1");
        }

        byte[] json;
        try
        {
            using var compressed = new MemoryStream(Convert.FromBase64String(trimmed[Prefix.Length..].ToString()));
            using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
            using var plain = new MemoryStream();
            gzip.CopyTo(plain);
            json = plain.ToArray();
        }
        catch (Exception exception) when (exception is FormatException or InvalidDataException)
        {
            throw new FormatException("the style string's data is not base64 encoded gzip: " + exception.Message, exception);
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var colors = new Dictionary<string, Color>(StringComparer.Ordinal);
            if (root.TryGetProperty("col", out var table) && table.ValueKind == JsonValueKind.Object)
            {
                foreach (var entry in table.EnumerateObject())
                {
                    colors[entry.Name] = ColorOf(entry.Value);
                }
            }

            return new DalamudStyle(
                root.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String ? name.GetString()! : "Dalamud style",
                colors,
                Number(root, "c"),
                Number(root, "g"),
                Number(root, "i"),
                Number(root, "k"),
                Number(root, "u"),
                Number(root, "d"));
        }
        catch (JsonException exception)
        {
            throw new FormatException("the style string's data is not a style: " + exception.Message, exception);
        }
    }

    private static float Number(JsonElement root, string key) =>
        root.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetSingle() : 0f;

    private static Color ColorOf(JsonElement value) =>
        new(Number(value, "X"), Number(value, "Y"), Number(value, "Z"), Number(value, "W"));
}

/// <summary>A Dalamud style as read: its name, its colours by ImGui colour name, its roundings and its window border size.</summary>
internal sealed record DalamudStyle(
    string Name,
    Dictionary<string, Color> Colors,
    float WindowRounding,
    float ChildRounding,
    float PopupRounding,
    float FrameRounding,
    float GrabRounding,
    float WindowBorderSize)
{
    public Color ColorOr(string name, Color fallback) => Colors.TryGetValue(name, out var color) ? color : fallback;
}

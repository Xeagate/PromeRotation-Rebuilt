using System;
using System.Globalization;
using System.Numerics;
using System.Text.Json;

namespace Glasswork;

internal static class ThemeReader
{
    private const string ExpectedObject = "expected an object";
    private const string ExpectedNumber = "expected a number";
    private const string ExpectedNumberOrNull = "expected a number or null";
    private const string ExpectedSwitch = "expected true or false";
    private const string ExpectedString = "expected a string";
    private const string ExpectedColor = "expected #RRGGBB or #RRGGBBAA";
    private const string ExpectedPair = "expected [width, height]";
    private const string ExpectedSchema = "expected a whole number from 1";
    private const string LoneSurrogateText = "expected text, found half of a surrogate pair (a \\uD800 to \\uDFFF escape alone)";
    private const string LoneSurrogateKey = "a key holds half of a surrogate pair (a \\uD800 to \\uDFFF escape alone)";
    private const int ShortHexDigits = 6;
    private const int LongHexDigits = 8;
    private const int PairLength = 2;
    private const int AlphaBits = 8;
    private const uint AlphaMask = 0xFF;
    private const float ByteRange = 255f;

    private static readonly JsonDocumentOptions Options = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
    };

    public static Look Read(string json)
    {
        using var document = Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw Failure(null, ThemeTokens.RootPath, ExpectedObject);
        }

        RejectLoneSurrogates(root, null);
        ReadSchema(root);
        var look = ReadBase(root);
        if (root.TryGetProperty(ThemeTokens.NameKey, out var name))
        {
            look.Name = Text(name, null, ThemeTokens.NameKey);
        }

        if (root.TryGetProperty(ThemeTokens.IsLightKey, out var isLight))
        {
            look.IsLight = Switch(isLight, null, ThemeTokens.IsLightKey);
        }

        ReadColors(root, look);
        ReadShape(root, look);
        ReadNumberGroup(root, ThemeTokens.SpacingKey, ThemeTokens.Spacing, look);
        ReadControls(root, look);
        ReadType(root, look);
        ReadMotion(root, look);
        ReadMaterials(root, look);
        ReadNumberGroup(root, ThemeTokens.GlassKey, ThemeTokens.Glass, look);
        if (root.TryGetProperty(ThemeTokens.GlassAmountKey, out var glassAmount))
        {
            look.GlassAmount = Number(glassAmount, null, ThemeTokens.GlassAmountKey);
        }

        if (TryGroup(root, null, ThemeTokens.AccessibilityKey, out var accessibility))
        {
            ReadSwitches(accessibility, ThemeTokens.AccessibilityKey, ThemeTokens.Accessibility, look);
            if (accessibility.TryGetProperty(ThemeTokens.ColorVisionKey, out var vision))
            {
                look.ColorVision = (ColorVision)Choice(vision, ThemeTokens.AccessibilityKey, ThemeTokens.ColorVisionKey, ThemeTokens.ColorVisionNames);
            }
        }

        return look;
    }

    private static JsonDocument Parse(string json)
    {
        try
        {
            return JsonDocument.Parse(json, Options);
        }
        catch (JsonException exception)
        {
            throw new FormatException($"{ThemeTokens.RootPath}: not valid JSON. {exception.Message}", exception);
        }
        catch (ArgumentException exception)
        {
            throw new FormatException($"{ThemeTokens.RootPath}: not valid JSON. {exception.Message}", exception);
        }
    }

    // JSON lets a string or a key escape half of a surrogate pair ("\uD800"), which is no text: reading it throws
    // InvalidOperationException. One pass over the document reports it as a FormatException naming where it is, before
    // any key is looked up.
    private static void RejectLoneSurrogates(JsonElement element, string? path)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            var length = element.GetArrayLength();
            for (var index = 0; index < length; index++)
            {
                RejectLoneSurrogates(element[index], ItemPath(path, index));
            }

            return;
        }

        if (element.ValueKind == JsonValueKind.String)
        {
            try
            {
                element.GetString();
            }
            catch (InvalidOperationException exception)
            {
                throw new FormatException($"{path ?? ThemeTokens.RootPath}: {LoneSurrogateText}", exception);
            }

            return;
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        using var properties = element.EnumerateObject();
        while (properties.MoveNext())
        {
            var property = properties.Current;
            string key;
            try
            {
                key = property.Name;
            }
            catch (InvalidOperationException exception)
            {
                throw new FormatException($"{path ?? ThemeTokens.RootPath}: {LoneSurrogateKey}", exception);
            }

            RejectLoneSurrogates(property.Value, path == null ? key : Path(path, key));
        }
    }

    private static string ItemPath(string? path, int index) =>
        string.Create(CultureInfo.InvariantCulture, $"{path ?? ThemeTokens.RootPath}[{index}]");

    private static void ReadSchema(JsonElement root)
    {
        if (!root.TryGetProperty(ThemeTokens.SchemaKey, out var schema))
        {
            return;
        }

        if (schema.ValueKind != JsonValueKind.Number || !schema.TryGetInt32(out var version) || version < 1)
        {
            throw Failure(null, ThemeTokens.SchemaKey, ExpectedSchema);
        }

        if (version > ThemeTokens.Schema)
        {
            throw Failure(null, ThemeTokens.SchemaKey, string.Create(CultureInfo.InvariantCulture,
                $"version {version} is newer than this Glasswork reads (up to {ThemeTokens.Schema}); update Glasswork to load this theme"));
        }
    }

    private static Look ReadBase(JsonElement root)
    {
        if (!root.TryGetProperty(ThemeTokens.BaseKey, out var value))
        {
            return Look.NeutralDark();
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            throw Failure(null, ThemeTokens.BaseKey, ThemeTokens.ExpectedBase);
        }

        var index = ThemeTokens.BaseIndex(value.GetString());
        if (index >= 0)
        {
            return Look.BuiltIn(index);
        }

        var light = root.TryGetProperty(ThemeTokens.IsLightKey, out var isLight) && isLight.ValueKind == JsonValueKind.True;
        return light ? Look.NeutralLight() : Look.NeutralDark();
    }

    private static void ReadColors(JsonElement root, Look look)
    {
        if (!TryGroup(root, null, ThemeTokens.ColorsKey, out var colors))
        {
            return;
        }

        var tokens = ThemeTokens.Colors;
        for (var index = 0; index < tokens.Length; index++)
        {
            if (colors.TryGetProperty(tokens[index].Key, out var value))
            {
                tokens[index].Set(look, ColorValue(value, ThemeTokens.ColorsKey, tokens[index].Key));
            }
        }
    }

    private static void ReadShape(JsonElement root, Look look)
    {
        if (!TryGroup(root, null, ThemeTokens.ShapeKey, out var shape))
        {
            return;
        }

        if (shape.TryGetProperty(ThemeTokens.CornerStyleKey, out var cornerStyle))
        {
            look.CornerStyle = (CornerStyle)Choice(cornerStyle, ThemeTokens.ShapeKey, ThemeTokens.CornerStyleKey, ThemeTokens.CornerStyleNames);
        }

        ReadNumbers(shape, ThemeTokens.ShapeKey, ThemeTokens.Shape, look);
        ReadSwitches(shape, ThemeTokens.ShapeKey, ThemeTokens.ShapeSwitches, look);
        if (shape.TryGetProperty(ThemeTokens.ControlRadiusKey, out var controlRadius))
        {
            look.ControlRadius = OptionalNumber(controlRadius, ThemeTokens.ShapeKey, ThemeTokens.ControlRadiusKey);
        }
    }

    private static void ReadControls(JsonElement root, Look look)
    {
        if (!TryGroup(root, null, ThemeTokens.ControlsKey, out var controls))
        {
            return;
        }

        ReadNumbers(controls, ThemeTokens.ControlsKey, ThemeTokens.Controls, look);
        if (controls.TryGetProperty(ThemeTokens.SwitchSizeKey, out var switchSize))
        {
            look.SwitchSize = Pair(switchSize, ThemeTokens.ControlsKey, ThemeTokens.SwitchSizeKey);
        }
    }

    private static void ReadType(JsonElement root, Look look)
    {
        if (!TryGroup(root, null, ThemeTokens.TypeKey, out var type))
        {
            return;
        }

        ReadNumbers(type, ThemeTokens.TypeKey, ThemeTokens.Type, look);
        var names = ThemeTokens.RoleNames;
        for (var roleIndex = 0; roleIndex < names.Length; roleIndex++)
        {
            if (!TryGroup(type, ThemeTokens.TypeKey, names[roleIndex], out var entry))
            {
                continue;
            }

            var role = (TextRole)roleIndex;
            var path = Path(ThemeTokens.TypeKey, names[roleIndex]);
            var size = look.Type.Size(role);
            var weight = look.Type.Weight(role);
            if (entry.TryGetProperty(ThemeTokens.SizeKey, out var sizeValue))
            {
                size = Number(sizeValue, path, ThemeTokens.SizeKey);
            }

            if (entry.TryGetProperty(ThemeTokens.WeightKey, out var weightValue))
            {
                weight = (FontWeight)Choice(weightValue, path, ThemeTokens.WeightKey, ThemeTokens.WeightNames);
            }

            look.Type.Set(role, size, weight);
            if (entry.TryGetProperty(ThemeTokens.FaceKey, out var faceValue))
            {
                look.Type.SetFace(role, (TextRole)Choice(faceValue, path, ThemeTokens.FaceKey, ThemeTokens.RoleNames));
            }
        }
    }

    private static void ReadMotion(JsonElement root, Look look)
    {
        if (!TryGroup(root, null, ThemeTokens.MotionKey, out var motion))
        {
            return;
        }

        var springs = ThemeTokens.Springs;
        for (var index = 0; index < springs.Length; index++)
        {
            if (!TryGroup(motion, ThemeTokens.MotionKey, springs[index].Key, out var entry))
            {
                continue;
            }

            var path = Path(ThemeTokens.MotionKey, springs[index].Key);
            var spring = springs[index].Get(look);
            if (entry.TryGetProperty(ThemeTokens.DurationKey, out var duration))
            {
                spring = spring with { Duration = Number(duration, path, ThemeTokens.DurationKey) };
            }

            if (entry.TryGetProperty(ThemeTokens.BounceKey, out var bounce))
            {
                spring = spring with { Bounce = Number(bounce, path, ThemeTokens.BounceKey) };
            }

            springs[index].Set(look, spring);
        }

        ReadNumbers(motion, ThemeTokens.MotionKey, ThemeTokens.Motion, look);
    }

    private static void ReadMaterials(JsonElement root, Look look)
    {
        if (!TryGroup(root, null, ThemeTokens.MaterialsKey, out var materials))
        {
            return;
        }

        var tokens = ThemeTokens.Materials;
        for (var index = 0; index < tokens.Length; index++)
        {
            if (TryGroup(materials, ThemeTokens.MaterialsKey, tokens[index].Key, out var entry))
            {
                tokens[index].Set(look, Material(entry, Path(ThemeTokens.MaterialsKey, tokens[index].Key), tokens[index].Get(look)));
            }
        }
    }

    private static MaterialSpec Material(JsonElement entry, string path, MaterialSpec material)
    {
        if (entry.TryGetProperty(ThemeTokens.KindKey, out var kind))
        {
            material = material with { Kind = (MaterialKind)Choice(kind, path, ThemeTokens.KindKey, ThemeTokens.KindNames) };
        }

        if (entry.TryGetProperty(ThemeTokens.TintKey, out var tint))
        {
            material = material with { Tint = ColorValue(tint, path, ThemeTokens.TintKey) };
        }

        if (entry.TryGetProperty(ThemeTokens.TintAmountKey, out var tintAmount))
        {
            material = material with { TintAmount = Number(tintAmount, path, ThemeTokens.TintAmountKey) };
        }

        if (entry.TryGetProperty(ThemeTokens.IntensityKey, out var intensity))
        {
            material = material with { Intensity = Number(intensity, path, ThemeTokens.IntensityKey) };
        }

        if (entry.TryGetProperty(ThemeTokens.AmountKey, out var amount))
        {
            material = material with { Amount = OptionalNumber(amount, path, ThemeTokens.AmountKey) };
        }

        if (entry.TryGetProperty(ThemeTokens.AppearanceKey, out var appearance))
        {
            material = material with { Appearance = (MaterialAppearance)Choice(appearance, path, ThemeTokens.AppearanceKey, ThemeTokens.AppearanceNames) };
        }

        if (entry.TryGetProperty(ThemeTokens.LayeredKey, out var layered))
        {
            material = material with { Layered = Switch(layered, path, ThemeTokens.LayeredKey) };
        }

        if (entry.TryGetProperty(ThemeTokens.LensKey, out var lens))
        {
            material = material with { Lens = Number(lens, path, ThemeTokens.LensKey) };
        }

        if (entry.TryGetProperty(ThemeTokens.ShadeKey, out var shade))
        {
            material = material with { Shade = ColorValue(shade, path, ThemeTokens.ShadeKey) };
        }

        if (entry.TryGetProperty(ThemeTokens.SheenKey, out var sheen))
        {
            material = material with { Sheen = ColorValue(sheen, path, ThemeTokens.SheenKey) };
        }

        return material;
    }

    private static void ReadNumberGroup(JsonElement root, string key, ThemeToken<float>[] tokens, Look look)
    {
        if (TryGroup(root, null, key, out var group))
        {
            ReadNumbers(group, key, tokens, look);
        }
    }

    private static void ReadNumbers(JsonElement group, string path, ThemeToken<float>[] tokens, Look look)
    {
        for (var index = 0; index < tokens.Length; index++)
        {
            if (group.TryGetProperty(tokens[index].Key, out var value))
            {
                tokens[index].Set(look, Number(value, path, tokens[index].Key));
            }
        }
    }

    private static void ReadSwitches(JsonElement group, string path, ThemeToken<bool>[] tokens, Look look)
    {
        for (var index = 0; index < tokens.Length; index++)
        {
            if (group.TryGetProperty(tokens[index].Key, out var value))
            {
                tokens[index].Set(look, Switch(value, path, tokens[index].Key));
            }
        }
    }

    private static bool TryGroup(JsonElement parent, string? path, string key, out JsonElement group)
    {
        if (!parent.TryGetProperty(key, out group))
        {
            return false;
        }

        if (group.ValueKind != JsonValueKind.Object)
        {
            throw Failure(path, key, ExpectedObject);
        }

        return true;
    }

    private static float Number(JsonElement value, string? path, string key)
    {
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetSingle(out var number) || !float.IsFinite(number))
        {
            throw Failure(path, key, ExpectedNumber);
        }

        return number;
    }

    private static float? OptionalNumber(JsonElement value, string path, string key)
    {
        if (value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.Number || !value.TryGetSingle(out var number) || !float.IsFinite(number))
        {
            throw Failure(path, key, ExpectedNumberOrNull);
        }

        return number;
    }

    private static bool Switch(JsonElement value, string? path, string key) => value.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => throw Failure(path, key, ExpectedSwitch),
    };

    private static string Text(JsonElement value, string? path, string key)
    {
        if (value.ValueKind != JsonValueKind.String)
        {
            throw Failure(path, key, ExpectedString);
        }

        return value.GetString() ?? string.Empty;
    }

    private static int Choice(JsonElement value, string? path, string key, string[] names)
    {
        if (value.ValueKind == JsonValueKind.String)
        {
            for (var index = 0; index < names.Length; index++)
            {
                if (value.ValueEquals(names[index]))
                {
                    return index;
                }
            }
        }

        throw Failure(path, key, "expected one of " + string.Join(", ", names));
    }

    private static Vector2 Pair(JsonElement value, string path, string key)
    {
        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() != PairLength)
        {
            throw Failure(path, key, ExpectedPair);
        }

        var first = value[0];
        var second = value[1];
        if (first.ValueKind != JsonValueKind.Number || second.ValueKind != JsonValueKind.Number ||
            !first.TryGetSingle(out var width) || !second.TryGetSingle(out var height) || !float.IsFinite(width) || !float.IsFinite(height))
        {
            throw Failure(path, key, ExpectedPair);
        }

        return new Vector2(width, height);
    }

    private static Color ColorValue(JsonElement value, string path, string key)
    {
        if (value.ValueKind != JsonValueKind.String)
        {
            throw Failure(path, key, ExpectedColor);
        }

        var text = value.GetString();
        if (!TryParseHex(text, out var color))
        {
            throw Failure(path, key, ExpectedColor);
        }

        return color;
    }

    private static bool TryParseHex(ReadOnlySpan<char> text, out Color color)
    {
        color = default;
        if (text.Length < 1 || text[0] != '#')
        {
            return false;
        }

        var digits = text[1..];
        if (digits.Length != ShortHexDigits && digits.Length != LongHexDigits)
        {
            return false;
        }

        if (!uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var packed))
        {
            return false;
        }

        if (digits.Length == ShortHexDigits)
        {
            color = Color.FromHex(packed);
            return true;
        }

        color = Color.FromHex(packed >> AlphaBits, (packed & AlphaMask) / ByteRange);
        return true;
    }

    private static string Path(string group, string key) => group + "." + key;

    private static FormatException Failure(string? path, string key, string expectation) =>
        new(path == null ? $"{key}: {expectation}" : $"{path}.{key}: {expectation}");
}

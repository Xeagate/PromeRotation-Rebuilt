using System;
using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Glasswork;

internal static class ThemeWriter
{
    private const int HexLength = 9;
    private const int HexPerByte = 2;
    private const int NibbleBits = 4;
    private const int NibbleMask = 0xF;
    private const uint ByteMask = 0xFF;
    private const int OpaqueAlpha = 255;
    private const string HexDigits = "0123456789ABCDEF";

    // Color.ToAbgr's layout: red in the low byte, alpha in the high byte.
    private const int RedShift = 0;
    private const int GreenShift = 8;
    private const int BlueShift = 16;
    private const int AlphaShift = 24;

    private static readonly JsonWriterOptions Options = new()
    {
        Indented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string Write(Look look)
    {
        RejectNonFiniteNumbers(look);
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer, Options))
        {
            writer.WriteStartObject();
            writer.WriteNumber(ThemeTokens.SchemaKey, ThemeTokens.Schema);
            writer.WriteString(ThemeTokens.NameKey, look.Name);
            writer.WriteString(ThemeTokens.BaseKey, Look.BuiltInNameTable[ThemeTokens.BaseOf(look)]);
            writer.WriteBoolean(ThemeTokens.IsLightKey, look.IsLight);
            WriteColors(writer, look);
            WriteShape(writer, look);
            WriteGroup(writer, ThemeTokens.SpacingKey, ThemeTokens.Spacing, look);
            WriteControls(writer, look);
            WriteType(writer, look);
            WriteMotion(writer, look);
            WriteMaterials(writer, look);
            WriteGroup(writer, ThemeTokens.GlassKey, ThemeTokens.Glass, look);
            writer.WriteNumber(ThemeTokens.GlassAmountKey, look.GlassAmount);
            writer.WriteStartObject(ThemeTokens.AccessibilityKey);
            WriteSwitches(writer, ThemeTokens.Accessibility, look);
            writer.WriteString(ThemeTokens.ColorVisionKey, ThemeTokens.ColorVisionNames[(int)look.ColorVision]);
            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    // The reader refuses a number that is not finite, so the writer refuses one too rather than write a theme nothing
    // reads back (or let the JSON writer throw without saying which token).
    private static void RejectNonFiniteNumbers(Look look)
    {
        RejectNonFinite(ThemeTokens.ShapeKey, ThemeTokens.Shape, look);
        RejectNonFinite(ThemeTokens.ShapeKey + "." + ThemeTokens.ControlRadiusKey, look.ControlRadius ?? 0f);
        RejectNonFinite(ThemeTokens.SpacingKey, ThemeTokens.Spacing, look);
        RejectNonFinite(ThemeTokens.ControlsKey, ThemeTokens.Controls, look);
        RejectNonFinite(ThemeTokens.ControlsKey + "." + ThemeTokens.SwitchSizeKey + "[0]", look.SwitchSize.X);
        RejectNonFinite(ThemeTokens.ControlsKey + "." + ThemeTokens.SwitchSizeKey + "[1]", look.SwitchSize.Y);
        RejectNonFinite(ThemeTokens.TypeKey, ThemeTokens.Type, look);
        var roles = ThemeTokens.RoleNames;
        for (var roleIndex = 0; roleIndex < roles.Length; roleIndex++)
        {
            RejectNonFinite(Path(ThemeTokens.TypeKey, roles[roleIndex], ThemeTokens.SizeKey), look.Type.Size((TextRole)roleIndex));
        }

        var springs = ThemeTokens.Springs;
        for (var index = 0; index < springs.Length; index++)
        {
            var spring = springs[index].Get(look);
            RejectNonFinite(Path(ThemeTokens.MotionKey, springs[index].Key, ThemeTokens.DurationKey), spring.Duration);
            RejectNonFinite(Path(ThemeTokens.MotionKey, springs[index].Key, ThemeTokens.BounceKey), spring.Bounce);
        }

        RejectNonFinite(ThemeTokens.MotionKey, ThemeTokens.Motion, look);
        var materials = ThemeTokens.Materials;
        for (var index = 0; index < materials.Length; index++)
        {
            var material = materials[index].Get(look);
            RejectNonFinite(Path(ThemeTokens.MaterialsKey, materials[index].Key, ThemeTokens.TintAmountKey), material.TintAmount);
            RejectNonFinite(Path(ThemeTokens.MaterialsKey, materials[index].Key, ThemeTokens.IntensityKey), material.Intensity);
            RejectNonFinite(Path(ThemeTokens.MaterialsKey, materials[index].Key, ThemeTokens.AmountKey), material.Amount ?? 0f);
            RejectNonFinite(Path(ThemeTokens.MaterialsKey, materials[index].Key, ThemeTokens.LensKey), material.Lens);
        }

        RejectNonFinite(ThemeTokens.GlassKey, ThemeTokens.Glass, look);
        RejectNonFinite(ThemeTokens.GlassAmountKey, look.GlassAmount);
    }

    private static void RejectNonFinite(string group, ThemeToken<float>[] tokens, Look look)
    {
        for (var index = 0; index < tokens.Length; index++)
        {
            RejectNonFinite(group + "." + tokens[index].Key, tokens[index].Get(look));
        }
    }

    private static void RejectNonFinite(string path, float value)
    {
        if (!float.IsFinite(value))
        {
            throw new InvalidOperationException(string.Create(CultureInfo.InvariantCulture, $"{path}: {value} is not a finite number, and a theme holds finite numbers only"));
        }
    }

    private static string Path(string group, string entry, string key) => group + "." + entry + "." + key;

    private static void WriteColors(Utf8JsonWriter writer, Look look)
    {
        writer.WriteStartObject(ThemeTokens.ColorsKey);
        var tokens = ThemeTokens.Colors;
        for (var index = 0; index < tokens.Length; index++)
        {
            WriteColor(writer, tokens[index].Key, tokens[index].Get(look));
        }

        writer.WriteEndObject();
    }

    private static void WriteShape(Utf8JsonWriter writer, Look look)
    {
        writer.WriteStartObject(ThemeTokens.ShapeKey);
        writer.WriteString(ThemeTokens.CornerStyleKey, ThemeTokens.CornerStyleNames[(int)look.CornerStyle]);
        WriteNumbers(writer, ThemeTokens.Shape, look);
        WriteSwitches(writer, ThemeTokens.ShapeSwitches, look);
        WriteOptionalNumber(writer, ThemeTokens.ControlRadiusKey, look.ControlRadius);
        writer.WriteEndObject();
    }

    private static void WriteControls(Utf8JsonWriter writer, Look look)
    {
        writer.WriteStartObject(ThemeTokens.ControlsKey);
        WriteNumbers(writer, ThemeTokens.Controls, look);
        writer.WriteStartArray(ThemeTokens.SwitchSizeKey);
        writer.WriteNumberValue(look.SwitchSize.X);
        writer.WriteNumberValue(look.SwitchSize.Y);
        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static void WriteType(Utf8JsonWriter writer, Look look)
    {
        writer.WriteStartObject(ThemeTokens.TypeKey);
        WriteNumbers(writer, ThemeTokens.Type, look);
        var names = ThemeTokens.RoleNames;
        for (var roleIndex = 0; roleIndex < names.Length; roleIndex++)
        {
            var role = (TextRole)roleIndex;
            writer.WriteStartObject(names[roleIndex]);
            writer.WriteNumber(ThemeTokens.SizeKey, look.Type.Size(role));
            writer.WriteString(ThemeTokens.WeightKey, ThemeTokens.WeightNames[(int)look.Type.Weight(role)]);
            writer.WriteString(ThemeTokens.FaceKey, ThemeTokens.RoleNames[(int)look.Type.Face(role)]);
            writer.WriteEndObject();
        }

        writer.WriteEndObject();
    }

    private static void WriteMotion(Utf8JsonWriter writer, Look look)
    {
        writer.WriteStartObject(ThemeTokens.MotionKey);
        var springs = ThemeTokens.Springs;
        for (var index = 0; index < springs.Length; index++)
        {
            var spring = springs[index].Get(look);
            writer.WriteStartObject(springs[index].Key);
            writer.WriteNumber(ThemeTokens.DurationKey, spring.Duration);
            writer.WriteNumber(ThemeTokens.BounceKey, spring.Bounce);
            writer.WriteEndObject();
        }

        WriteNumbers(writer, ThemeTokens.Motion, look);
        writer.WriteEndObject();
    }

    private static void WriteMaterials(Utf8JsonWriter writer, Look look)
    {
        writer.WriteStartObject(ThemeTokens.MaterialsKey);
        var materials = ThemeTokens.Materials;
        for (var index = 0; index < materials.Length; index++)
        {
            WriteMaterial(writer, materials[index].Key, materials[index].Get(look));
        }

        writer.WriteEndObject();
    }

    private static void WriteMaterial(Utf8JsonWriter writer, string key, MaterialSpec material)
    {
        writer.WriteStartObject(key);
        writer.WriteString(ThemeTokens.KindKey, ThemeTokens.KindNames[(int)material.Kind]);
        WriteColor(writer, ThemeTokens.TintKey, material.Tint);
        writer.WriteNumber(ThemeTokens.TintAmountKey, material.TintAmount);
        writer.WriteNumber(ThemeTokens.IntensityKey, material.Intensity);
        WriteOptionalNumber(writer, ThemeTokens.AmountKey, material.Amount);
        writer.WriteString(ThemeTokens.AppearanceKey, ThemeTokens.AppearanceNames[(int)material.Appearance]);
        writer.WriteBoolean(ThemeTokens.LayeredKey, material.Layered);
        writer.WriteNumber(ThemeTokens.LensKey, material.Lens);
        WriteColor(writer, ThemeTokens.ShadeKey, material.Shade);
        WriteColor(writer, ThemeTokens.SheenKey, material.Sheen);
        writer.WriteEndObject();
    }

    private static void WriteGroup(Utf8JsonWriter writer, string key, ThemeToken<float>[] tokens, Look look)
    {
        writer.WriteStartObject(key);
        WriteNumbers(writer, tokens, look);
        writer.WriteEndObject();
    }

    private static void WriteNumbers(Utf8JsonWriter writer, ThemeToken<float>[] tokens, Look look)
    {
        for (var index = 0; index < tokens.Length; index++)
        {
            writer.WriteNumber(tokens[index].Key, tokens[index].Get(look));
        }
    }

    private static void WriteOptionalNumber(Utf8JsonWriter writer, string key, float? value)
    {
        if (value is { } number)
        {
            writer.WriteNumber(key, number);
            return;
        }

        writer.WriteNull(key);
    }

    private static void WriteSwitches(Utf8JsonWriter writer, ThemeToken<bool>[] tokens, Look look)
    {
        for (var index = 0; index < tokens.Length; index++)
        {
            writer.WriteBoolean(tokens[index].Key, tokens[index].Get(look));
        }
    }

    private static void WriteColor(Utf8JsonWriter writer, string key, Color color)
    {
        Span<char> hex = stackalloc char[HexLength];
        writer.WriteString(key, hex[..FormatHex(color, hex)]);
    }

    private static int FormatHex(Color color, Span<char> destination)
    {
        var packed = color.ToAbgr();
        var alpha = Channel(packed, AlphaShift);
        destination[0] = '#';
        var written = 1;
        written += WriteByte(Channel(packed, RedShift), destination[written..]);
        written += WriteByte(Channel(packed, GreenShift), destination[written..]);
        written += WriteByte(Channel(packed, BlueShift), destination[written..]);
        if (alpha != OpaqueAlpha)
        {
            written += WriteByte(alpha, destination[written..]);
        }

        return written;
    }

    private static int Channel(uint packed, int shift) => (int)((packed >> shift) & ByteMask);

    private static int WriteByte(int value, Span<char> destination)
    {
        destination[0] = HexDigits[value >> NibbleBits];
        destination[1] = HexDigits[value & NibbleMask];
        return HexPerByte;
    }
}

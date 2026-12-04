using System;
using System.Globalization;

namespace Glasswork;

/// <summary>
/// Reads a Base16 or Base24 scheme, in the original format (<c>scheme:</c> and <c>base00:</c> to <c>base0F:</c> at the
/// top level, bare hex) or the tinted-theming one (<c>name:</c>, <c>variant:</c> and a <c>palette:</c> map of
/// <c>#</c> hex): the one flat key and value per line that both formats hold. Base24's <c>base10</c> to <c>base17</c>
/// are read and not used.
/// </summary>
internal static class Base16Reader
{
    public const int BaseColors = 16;

    private const string NameKey = "name";
    private const string SchemeKey = "scheme";
    private const string VariantKey = "variant";
    private const string LightVariant = "light";
    private const string DarkVariant = "dark";

    public static Base16Scheme Read(string text)
    {
        var colors = new Color[BaseColors];
        var seen = 0;
        string? name = null;
        bool? light = null;
        var lines = text.AsSpan();
        foreach (var range in lines.Split('\n'))
        {
            var line = WithoutComment(lines[range]).Trim();
            var colon = line.IndexOf(':');
            if (colon <= 0)
            {
                continue;
            }

            var key = line[..colon].Trim();
            var value = Unquote(line[(colon + 1)..].Trim());
            if (TryBaseIndex(key, out var index))
            {
                if (index < BaseColors)
                {
                    colors[index] = ColorOf(value, key);
                    seen |= 1 << index;
                }

                continue;
            }

            if (key.Equals(NameKey, StringComparison.OrdinalIgnoreCase) || (name == null && key.Equals(SchemeKey, StringComparison.OrdinalIgnoreCase)))
            {
                name = value.ToString();
            }
            else if (key.Equals(VariantKey, StringComparison.OrdinalIgnoreCase))
            {
                light = value.Equals(LightVariant, StringComparison.OrdinalIgnoreCase) ? true
                    : value.Equals(DarkVariant, StringComparison.OrdinalIgnoreCase) ? false
                    : null;
            }
        }

        for (var index = 0; index < BaseColors; index++)
        {
            if ((seen & (1 << index)) == 0)
            {
                throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"base{index:X2}: missing; a Base16 scheme names base00 to base0F"));
            }
        }

        return new Base16Scheme(name ?? "Base16", colors, light ?? colors[0].RelativeLuminance > 0.5f);
    }

    private static bool TryBaseIndex(ReadOnlySpan<char> key, out int index)
    {
        index = -1;
        return key.Length == 6 && key.StartsWith("base", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(key[4..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out index);
    }

    private static Color ColorOf(ReadOnlySpan<char> value, ReadOnlySpan<char> key)
    {
        var hex = value.StartsWith("#") ? value[1..] : value;
        if (hex.Length != 6 || !uint.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb))
        {
            throw new FormatException($"{key}: expected a colour as RRGGBB or #RRGGBB, got '{value}'");
        }

        return Color.FromHex(rgb);
    }

    private static ReadOnlySpan<char> WithoutComment(ReadOnlySpan<char> line)
    {
        var quote = '\0';
        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];
            if (quote != '\0')
            {
                quote = character == quote ? '\0' : quote;
                continue;
            }

            if (character is '"' or '\'')
            {
                quote = character;
                continue;
            }

            if (character == '#' && (index == 0 || char.IsWhiteSpace(line[index - 1])))
            {
                return line[..index];
            }
        }

        return line;
    }

    private static ReadOnlySpan<char> Unquote(ReadOnlySpan<char> value)
    {
        if (value.Length >= 2 && value[0] is '"' or '\'' && value[^1] == value[0])
        {
            return value[1..^1];
        }

        return value;
    }
}

/// <summary>A Base16 scheme as read: its name, its sixteen colours base00 to base0F, and whether it is a light one.</summary>
internal readonly record struct Base16Scheme(string Name, Color[] Colors, bool IsLight);

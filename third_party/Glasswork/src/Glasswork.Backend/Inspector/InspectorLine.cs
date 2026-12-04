using System;
using System.Globalization;
using Dalamud.Bindings.ImGui;
using Glasswork.Layout;

namespace Glasswork.Backend;

/// <summary>
/// One line of the inspector's card or panel, written into a stack buffer the caller owns: text, numbers in the
/// invariant culture, hex colours and ids, layout dimensions and insets. Writes past the buffer are dropped, so a long
/// window name shortens the line instead of throwing; nothing allocates.
/// </summary>
internal ref struct InspectorLine
{
    /// <summary>The characters a line buffer holds: room for the longest line the card writes.</summary>
    public const int Capacity = 96;

    private const string NumberFormat = "0.#";
    private const string TwoDecimals = "0.00";
    private const string ShortIdFormat = "X8";
    private const string LongIdFormat = "X16";
    private const int LongIdDigits = 16;

    private readonly Span<char> buffer;
    private int length;

    /// <summary>Starts an empty line in <paramref name="buffer"/>.</summary>
    public InspectorLine(Span<char> buffer)
    {
        this.buffer = buffer;
        length = 0;
    }

    /// <summary>What was written so far.</summary>
    public readonly ReadOnlySpan<char> Text => buffer[..length];

    /// <summary>Appends text, as much of it as fits.</summary>
    public void Append(scoped ReadOnlySpan<char> text)
    {
        var room = buffer.Length - length;
        var count = Math.Min(room, text.Length);
        text[..count].CopyTo(buffer[length..]);
        length += count;
    }

    /// <summary>Appends a number with at most one decimal, in the invariant culture: 24, 0.5, -3.</summary>
    public void Number(float value) => Format(value, NumberFormat);

    /// <summary>Appends a contrast ratio with two decimals and its ":1": 4.52:1.</summary>
    public void Ratio(float ratio)
    {
        Format(ratio, TwoDecimals);
        Append(":1");
    }

    /// <summary>Appends a duration with two decimals and its unit: 0.42 ms.</summary>
    public void Milliseconds(double milliseconds)
    {
        Format((float)milliseconds, TwoDecimals);
        Append(" ms");
    }

    /// <summary>Appends a colour packed the ImGui way as #RRGGBBAA.</summary>
    public void Hex(uint abgr)
    {
        Span<char> hex = stackalloc char[ContentHex.MaxLength];
        Append(hex[..ContentHex.Format(Color.FromAbgr(abgr).ToVector4(), true, hex)]);
    }

    /// <summary>Appends an id as 0x and eight hex digits, or sixteen when it needs them.</summary>
    public void Id(ulong id)
    {
        Append("0x");
        Span<char> digits = stackalloc char[LongIdDigits];
        id.TryFormat(digits, out var written, id > uint.MaxValue ? LongIdFormat : ShortIdFormat, CultureInfo.InvariantCulture);
        Append(digits[..written]);
    }

    /// <summary>Appends a width and a height as "120 x 44".</summary>
    public void Size(float width, float height)
    {
        Number(width);
        Append(" x ");
        Number(height);
    }

    /// <summary>Appends a position as "24, 120".</summary>
    public void Position(float x, float y)
    {
        Number(x);
        Append(", ");
        Number(y);
    }

    /// <summary>Appends a layout dimension: Auto, a logical length, "Fill 2" or a percentage.</summary>
    public void Dimension(Dimension dimension)
    {
        switch (dimension.Kind)
        {
            case DimensionKind.Pixels:
                Number(dimension.Value);
                return;
            case DimensionKind.Fill:
                Append("Fill ");
                Number(dimension.Value);
                return;
            case DimensionKind.Fraction:
                Number(dimension.Value * 100f);
                Append("%");
                return;
            default:
                Append("Auto");
                return;
        }
    }

    /// <summary>Appends insets as one number when every side is equal, else top, right, bottom and left.</summary>
    public void Insets(Insets insets)
    {
        Number(insets.Top);
        if (insets.Top == insets.Right && insets.Top == insets.Bottom && insets.Top == insets.Left)
        {
            return;
        }

        Append(" ");
        Number(insets.Right);
        Append(" ");
        Number(insets.Bottom);
        Append(" ");
        Number(insets.Left);
    }

    /// <summary>Appends a layout's axis, alignment and justification: "Vertical, Stretch, Start".</summary>
    public void Flow(in LayoutStyle layout)
    {
        Append(layout.Axis == Axis.Horizontal ? "Horizontal" : "Vertical");
        Append(", ");
        Append(layout.Align switch
        {
            Align.Center => "Center",
            Align.End => "End",
            Align.Stretch => "Stretch",
            _ => "Start",
        });
        Append(", ");
        Append(layout.Justify switch
        {
            Justify.Center => "Center",
            Justify.End => "End",
            Justify.SpaceBetween => "SpaceBetween",
            Justify.SpaceAround => "SpaceAround",
            Justify.SpaceEvenly => "SpaceEvenly",
            _ => "Start",
        });
    }

    /// <summary>Appends what a colour was painted as.</summary>
    public void Role(InspectorRole role) => Append(role switch
    {
        InspectorRole.Glass => "Glass",
        InspectorRole.Border => "Border",
        InspectorRole.Line => "Line",
        InspectorRole.Shadow => "Shadow",
        InspectorRole.Ink => "Ink",
        _ => "Fill",
    });

    /// <summary>Appends a key's letter or digit, or nothing for another key.</summary>
    public void Key(ImGuiKey key)
    {
        if (key >= ImGuiKey.A && key <= ImGuiKey.Z)
        {
            Append((char)('A' + (key - ImGuiKey.A)));
            return;
        }

        if (key >= ImGuiKey.Key0 && key <= ImGuiKey.Key9)
        {
            Append((char)('0' + (key - ImGuiKey.Key0)));
        }
    }

    private void Append(char character)
    {
        if (length >= buffer.Length)
        {
            return;
        }

        buffer[length] = character;
        length++;
    }

    private void Format(float value, string format)
    {
        if (value.TryFormat(buffer[length..], out var written, format, CultureInfo.InvariantCulture))
        {
            length += written;
        }
    }
}

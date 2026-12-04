using System;
using System.Text;

namespace Glasswork.Backend;

// One entry of GwStrings: the text and its UTF-8 bytes, made once when the text is set so a frame that draws it
// converts nothing. The bytes end in a zero past the span, as a u8 literal's do, for ImGui calls that read a C string.
internal sealed class UiText
{
    private readonly byte[] utf8;

    public UiText(string text)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);
        Text = text;
        utf8 = new byte[Encoding.UTF8.GetByteCount(text) + 1];
        Encoding.UTF8.GetBytes(text.AsSpan(), utf8.AsSpan());
    }

    public string Text { get; }

    public ReadOnlySpan<byte> Utf8 => utf8.AsSpan(0, utf8.Length - 1);
}

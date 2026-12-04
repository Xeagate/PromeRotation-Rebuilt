using System;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

internal static class ContentKeys
{
    public const int None = 0;
    public const int MaxNameLength = 16;

    private const int FirstNamedCode = (int)ImGuiKey.NamedKeyBegin;
    private const int FirstGamepadCode = (int)ImGuiKey.GamepadStart;
    private const int FirstDigitCode = (int)ImGuiKey.Key0;
    private const int LastDigitCode = (int)ImGuiKey.Key9;
    private const int FirstLetterCode = (int)ImGuiKey.A;
    private const int LastLetterCode = (int)ImGuiKey.Z;
    private const int FirstFunctionCode = (int)ImGuiKey.F1;
    private const int LastFunctionCode = (int)ImGuiKey.F12;
    private const int FirstKeypadCode = (int)ImGuiKey.Keypad0;
    private const int LastKeypadCode = (int)ImGuiKey.Keypad9;

    // Win32 virtual-key codes, from winuser.h.
    private const int VirtualKey0 = 0x30;
    private const int VirtualKeyA = 0x41;
    private const int VirtualKeyNumpad0 = 0x60;
    private const int VirtualKeyF1 = 0x70;
    private const int FunctionKeyCount = 24;
    private const int DigitCount = 10;
    private const int LetterCount = 26;
    private const int VirtualKeyCount = 256;
    private const string NoneName = "None";
    private const string FallbackPrefix = "Key 0x";

    private static readonly string?[] Names = BuildNames();

    public static bool IsBindable(int imGuiKeyCode) => imGuiKeyCode >= FirstNamedCode && imGuiKeyCode < FirstGamepadCode;

    public static int VirtualKeyFor(ImGuiKey key) => VirtualKeyForCode((int)key);

    public static int VirtualKeyForCode(int imGuiKeyCode)
    {
        if (imGuiKeyCode >= FirstDigitCode && imGuiKeyCode <= LastDigitCode)
        {
            return VirtualKey0 + (imGuiKeyCode - FirstDigitCode);
        }

        if (imGuiKeyCode >= FirstLetterCode && imGuiKeyCode <= LastLetterCode)
        {
            return VirtualKeyA + (imGuiKeyCode - FirstLetterCode);
        }

        if (imGuiKeyCode >= FirstFunctionCode && imGuiKeyCode <= LastFunctionCode)
        {
            return VirtualKeyF1 + (imGuiKeyCode - FirstFunctionCode);
        }

        if (imGuiKeyCode >= FirstKeypadCode && imGuiKeyCode <= LastKeypadCode)
        {
            return VirtualKeyNumpad0 + (imGuiKeyCode - FirstKeypadCode);
        }

        return imGuiKeyCode switch
        {
            (int)ImGuiKey.Tab => 0x09,
            (int)ImGuiKey.LeftArrow => 0x25,
            (int)ImGuiKey.RightArrow => 0x27,
            (int)ImGuiKey.UpArrow => 0x26,
            (int)ImGuiKey.DownArrow => 0x28,
            (int)ImGuiKey.PageUp => 0x21,
            (int)ImGuiKey.PageDown => 0x22,
            (int)ImGuiKey.Home => 0x24,
            (int)ImGuiKey.End => 0x23,
            (int)ImGuiKey.Insert => 0x2D,
            (int)ImGuiKey.Delete => 0x2E,
            (int)ImGuiKey.Backspace => 0x08,
            (int)ImGuiKey.Space => 0x20,
            (int)ImGuiKey.Enter => 0x0D,
            (int)ImGuiKey.Escape => 0x1B,
            (int)ImGuiKey.LeftCtrl => 0x11,
            (int)ImGuiKey.RightCtrl => 0x11,
            (int)ImGuiKey.LeftShift => 0x10,
            (int)ImGuiKey.RightShift => 0x10,
            (int)ImGuiKey.LeftAlt => 0x12,
            (int)ImGuiKey.RightAlt => 0x12,
            (int)ImGuiKey.LeftSuper => 0x5B,
            (int)ImGuiKey.RightSuper => 0x5C,
            (int)ImGuiKey.Menu => 0x5D,
            (int)ImGuiKey.Apostrophe => 0xDE,
            (int)ImGuiKey.Comma => 0xBC,
            (int)ImGuiKey.Minus => 0xBD,
            (int)ImGuiKey.Period => 0xBE,
            (int)ImGuiKey.Slash => 0xBF,
            (int)ImGuiKey.Semicolon => 0xBA,
            (int)ImGuiKey.Equal => 0xBB,
            (int)ImGuiKey.LeftBracket => 0xDB,
            (int)ImGuiKey.Backslash => 0xDC,
            (int)ImGuiKey.RightBracket => 0xDD,
            (int)ImGuiKey.GraveAccent => 0xC0,
            (int)ImGuiKey.CapsLock => 0x14,
            (int)ImGuiKey.ScrollLock => 0x91,
            (int)ImGuiKey.NumLock => 0x90,
            (int)ImGuiKey.PrintScreen => 0x2C,
            (int)ImGuiKey.Pause => 0x13,
            (int)ImGuiKey.KeypadDecimal => 0x6E,
            (int)ImGuiKey.KeypadDivide => 0x6F,
            (int)ImGuiKey.KeypadMultiply => 0x6A,
            (int)ImGuiKey.KeypadSubtract => 0x6D,
            (int)ImGuiKey.KeypadAdd => 0x6B,
            (int)ImGuiKey.KeypadEnter => 0x0D,
            _ => None,
        };
    }

    public static ReadOnlySpan<char> Name(int virtualKey, Span<char> buffer)
    {
        if (virtualKey == None)
        {
            return NoneName;
        }

        if (virtualKey > 0 && virtualKey < Names.Length && Names[virtualKey] is { } known)
        {
            return known;
        }

        if (buffer.Length < MaxNameLength)
        {
            throw new ArgumentException($"The buffer needs {MaxNameLength} characters; it holds {buffer.Length}.", nameof(buffer));
        }

        FallbackPrefix.AsSpan().CopyTo(buffer);
        virtualKey.TryFormat(buffer[FallbackPrefix.Length..], out var written, "X2");
        return buffer[..(FallbackPrefix.Length + written)];
    }

    private static string?[] BuildNames()
    {
        var names = new string?[VirtualKeyCount];
        for (var digit = 0; digit < DigitCount; digit++)
        {
            names[VirtualKey0 + digit] = ((char)('0' + digit)).ToString();
            names[VirtualKeyNumpad0 + digit] = "Num " + digit;
        }

        for (var letter = 0; letter < LetterCount; letter++)
        {
            names[VirtualKeyA + letter] = ((char)('A' + letter)).ToString();
        }

        for (var function = 0; function < FunctionKeyCount; function++)
        {
            names[VirtualKeyF1 + function] = "F" + (function + 1);
        }

        names[0x08] = "Backspace";
        names[0x09] = "Tab";
        names[0x0D] = "Enter";
        names[0x10] = "Shift";
        names[0x11] = "Ctrl";
        names[0x12] = "Alt";
        names[0x13] = "Pause";
        names[0x14] = "Caps Lock";
        names[0x1B] = "Esc";
        names[0x20] = "Space";
        names[0x21] = "Page Up";
        names[0x22] = "Page Down";
        names[0x23] = "End";
        names[0x24] = "Home";
        names[0x25] = "Left";
        names[0x26] = "Up";
        names[0x27] = "Right";
        names[0x28] = "Down";
        names[0x2C] = "Print Screen";
        names[0x2D] = "Insert";
        names[0x2E] = "Delete";
        names[0x5B] = "Win";
        names[0x5C] = "Win";
        names[0x5D] = "Menu";
        names[0x6A] = "Num *";
        names[0x6B] = "Num +";
        names[0x6D] = "Num -";
        names[0x6E] = "Num .";
        names[0x6F] = "Num /";
        names[0x90] = "Num Lock";
        names[0x91] = "Scroll Lock";
        names[0xA0] = "Shift";
        names[0xA1] = "Shift";
        names[0xA2] = "Ctrl";
        names[0xA3] = "Ctrl";
        names[0xA4] = "Alt";
        names[0xA5] = "Alt";
        names[0xBA] = ";";
        names[0xBB] = "=";
        names[0xBC] = ",";
        names[0xBD] = "-";
        names[0xBE] = ".";
        names[0xBF] = "/";
        names[0xC0] = "`";
        names[0xDB] = "[";
        names[0xDC] = "\\";
        names[0xDD] = "]";
        names[0xDE] = "'";
        return names;
    }
}

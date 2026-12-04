using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

public static partial class Gw
{
    private const int MaxFormDepth = 4;
    private const int MaxFormTextLength = 512;

    // FontAwesome Free Solid: circle-exclamation.
    private const string FormErrorGlyph = "";

    private static readonly FormState LooseForm = new();
    private static readonly FormState?[] FormStack = new FormState?[MaxFormDepth];
    private static int formDepth;
    private static int formOverflow;

    private static ReadOnlySpan<byte> DefaultFloatFormat => "%.2f"u8;

    private enum FormInput
    {
        Text,
        Whole,
        Number,
    }

    /// <summary>
    /// Opens a form: pushes <paramref name="id"/> as an id scope and starts a pass over <paramref name="state"/>, so the
    /// <c>Form*Field</c> calls until <see cref="EndForm"/> keep their errors, touched and dirty state there and
    /// <see cref="FormSubmit"/> knows whether the form is valid. Forms nest up to four deep. Always pair it with
    /// <see cref="EndForm"/>.
    /// </summary>
    public static void BeginForm(ImU8String id, FormState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (formDepth >= MaxFormDepth)
        {
            id.Recycle();
            formOverflow++;
            return;
        }

        ImGui.PushID(id);
        state.BeginPass(Frame.FrameIndex);
        FormStack[formDepth] = state;
        formDepth++;
    }

    /// <summary>Closes the form opened by <see cref="BeginForm"/>: its <see cref="FormState.IsValid"/> now reads what this frame's fields reported.</summary>
    public static void EndForm()
    {
        if (formOverflow > 0)
        {
            formOverflow--;
            return;
        }

        if (formDepth == 0)
        {
            return;
        }

        formDepth--;
        FormStack[formDepth]!.EndPass();
        FormStack[formDepth] = null;
        ImGui.PopID();
    }

    /// <summary>
    /// A labelled text field: the label in Subheadline above a field as wide as the item width (the available width
    /// without one), with the <paramref name="hint"/> as its placeholder, and a help line in Footnote and
    /// <c>SecondaryLabel</c> under it. When <paramref name="rule"/> rejects the text and the field was left after an
    /// edit (or the form shows its errors), the rule's message replaces the help line in <c>Destructive</c> after a
    /// warning glyph and the field's border turns <c>Destructive</c>. The rule runs only when the text changed. The
    /// field and its lines form one ImGui group, so <c>ImGui.IsItemDeactivatedAfterEdit</c> works afterwards. Returns
    /// true on the frames the text changed.
    /// </summary>
    public static bool FormTextField(ImU8String label, ref string text, FieldRule<string>? rule = null, ImU8String hint = default, ImU8String help = default)
    {
        var whole = 0;
        var number = 0f;
        return FormField(FormInput.Text, label, ref text, ref whole, ref number, rule, hint, default, help);
    }

    /// <summary>
    /// A labelled whole number field laid out as <see cref="FormTextField"/>: typing edits the number, and
    /// <paramref name="rule"/> (a range, say) explains a value it rejects under the field. Returns true on the frames
    /// the value changed.
    /// </summary>
    public static bool FormIntField(ImU8String label, ref int value, FieldRule<int>? rule = null, ImU8String help = default)
    {
        var text = string.Empty;
        var number = 0f;
        return FormField(FormInput.Whole, label, ref text, ref value, ref number, rule, default, default, help);
    }

    /// <summary>
    /// A labelled number field laid out as <see cref="FormTextField"/>, showing the value with <paramref name="format"/>
    /// (an ImGui printf format such as "%.1f"; two decimals when empty). Returns true on the frames the value changed.
    /// </summary>
    public static bool FormFloatField(ImU8String label, ref float value, FieldRule<float>? rule = null, ImU8String format = default, ImU8String help = default)
    {
        var text = string.Empty;
        var whole = 0;
        return FormField(FormInput.Number, label, ref text, ref whole, ref value, rule, default, format, help);
    }

    /// <summary>
    /// The form's submit button: a <see cref="ButtonStyle.Prominent"/> button labelled <paramref name="label"/>
    /// (<see cref="GwStrings.Submit"/>, "Submit" until a plugin sets it, when empty). A press on a valid form returns true. A press on an invalid form shows every field's error
    /// and returns false, and from then on the button stays disabled until the errors are fixed.
    /// </summary>
    public static bool FormSubmit(ImU8String label = default)
    {
        var form = CurrentForm;
        var invalid = form.ErrorsThisPass > 0 || !form.IsValid;
        var blocked = invalid && form.ShowErrors;
        if (blocked)
        {
            ImGui.BeginDisabled();
        }

        bool pressed;
        if (label.IsEmpty)
        {
            label.Recycle();
            pressed = Button(GwStrings.SubmitUtf8, ButtonStyle.Prominent);
        }
        else
        {
            pressed = Button(label, ButtonStyle.Prominent);
        }

        if (blocked)
        {
            ImGui.EndDisabled();
        }

        if (!pressed)
        {
            return false;
        }

        if (invalid)
        {
            form.ShowErrors = true;
            return false;
        }

        return true;
    }

    /// <summary>The form the fields report to: the innermost open one, or a shared one for fields drawn outside a form.</summary>
    internal static FormState CurrentForm => formDepth > 0 ? FormStack[formDepth - 1]! : LooseForm;

    private static bool FormField<TValue>(FormInput kind, ImU8String label, ref string text, ref int whole, ref float number, FieldRule<TValue>? rule, ImU8String hint, ImU8String format, ImU8String help)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        var form = CurrentForm;
        form.BeginPass(Frame.FrameIndex);
        Span<char> labelStack = stackalloc char[ControlsText.StackChars];
        var labelChars = ControlsText.Visible(label.Span, labelStack, out var labelRented);
        Span<char> helpStack = stackalloc char[ContentChars.StackLength];
        using var helpChars = new ContentChars(help.Span, helpStack);
        help.Recycle();
        PushFieldId(label);
        var drawList = ImGui.GetWindowDrawList();
        var disabled = IsDisabled();
        var origin = ImGui.GetCursorScreenPos();
        var width = ItemWidth(MathF.Max(ImGui.GetContentRegionAvail().X, 1f));
        ImGui.BeginGroup();
        var labelHeight = 0f;
        if (!labelChars.IsEmpty)
        {
            labelHeight = TextPaint.LineHeight(TextRole.Subheadline, look, scale) + ImGui.GetStyle().ItemSpacing.Y;
            TextPaint.Draw(drawList, origin, labelChars, TextRole.Subheadline, Dimmed(look.Label, disabled), look, scale);
        }

        ref var field = ref form.FieldFor(ImGui.GetID("##gw-form"u8));
        var changed = DrawFormInput(kind, origin, labelHeight, width, ref text, ref whole, ref number, hint, format, out var box, out var focus, out var id, out var keyboardFocused);
        var left = ImGui.IsItemDeactivatedAfterEdit();
        MarkCommitted(left);
        if (changed)
        {
            form.MarkDirty();
        }

        if (left)
        {
            field.Touched = true;
        }

        var valid = Check(ref field, kind, text, whole, number, rule);
        if (!valid)
        {
            form.ReportError();
        }

        var showsError = !valid && (field.Touched || form.ShowErrors);
        var radius = ControlCorners(box, Corners.All(Px(look.RadiusMedium)));
        DrawFormBorder(drawList, look, box, radius, focus, showsError, disabled);
        FocusRing(drawList, new Item(box, box, id, false, false, false, keyboardFocused, disabled), radius, look.CornerStyle, FormKindName(kind));
        var lineTop = box.Max.Y + Px(look.SpaceExtraSmall);
        var reserves = rule != null || !helpChars.IsEmpty;
        var lineHeight = reserves ? DrawFormLine(drawList, look, scale, new Vector2(origin.X, lineTop), width, helpChars.Span, showsError ? field.Error.AsSpan() : default, showsError, disabled) : 0f;
        ImGui.SetCursorScreenPos(new Vector2(origin.X, reserves ? lineTop : box.Max.Y));
        ImGui.Dummy(new Vector2(width, MathF.Max(lineHeight, 1f)));
        ImGui.EndGroup();
        ImGui.PopID();
        ControlsText.Release(labelRented);
        return changed;
    }

    private static string FormKindName(FormInput kind) => kind switch
    {
        FormInput.Whole => nameof(FormIntField),
        FormInput.Number => nameof(FormFloatField),
        _ => nameof(FormTextField),
    };

    private static bool DrawFormInput(FormInput kind, Vector2 origin, float labelHeight, float width, ref string text, ref int whole, ref float number, ImU8String hint, ImU8String format, out Rect box, out float focus, out uint id, out bool keyboardFocused)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        var drawList = ImGui.GetWindowDrawList();
        var disabled = IsDisabled();
        ImGui.PushFont(TextPaint.FontFor(TextRole.Body, look, scale));
        var fontSize = ImGui.GetFontSize();
        var fieldHeight = MathF.Max(Px(look.ControlHeight), fontSize + 2f * Px(look.SpaceExtraSmall));
        var itemHeight = MathF.Max(fieldHeight, Px(look.MinHit));
        var inset = (itemHeight - fieldHeight) * 0.5f;
        var itemTop = origin.Y + labelHeight;
        box = Rect.FromSize(new Vector2(origin.X, itemTop + inset), new Vector2(width, fieldHeight));
        var radius = ControlCorners(box, Corners.All(Px(look.RadiusMedium)));
        Paint.Fill(drawList, box, radius, look.CornerStyle, Dimmed(Accessible.Surface(look, look.TertiaryBackground), disabled));
        ImGui.SetCursorScreenPos(new Vector2(origin.X, itemTop));
        id = ImGui.GetID("##gw-form-input"u8);
        ImGui.SetNextItemWidth(width);
        PushInputStyle(look, Px(look.SpaceMedium), (itemHeight - fontSize) * 0.5f, radius.TopLeft);
        bool changed;
        switch (kind)
        {
            case FormInput.Whole:
                hint.Recycle();
                format.Recycle();
                changed = ImGui.InputInt("##gw-form-input"u8, ref whole, 0, 0);
                break;
            case FormInput.Number:
                hint.Recycle();
                changed = format.IsEmpty
                    ? ImGui.InputFloat("##gw-form-input"u8, ref number, 0f, 0f, DefaultFloatFormat)
                    : ImGui.InputFloat("##gw-form-input"u8, ref number, 0f, 0f, format);
                if (format.IsEmpty)
                {
                    format.Recycle();
                }

                break;
            default:
                format.Recycle();
                if (hint.IsEmpty)
                {
                    hint.Recycle();
                    changed = ImGui.InputText("##gw-form-input"u8, ref text, MaxFormTextLength);
                }
                else
                {
                    changed = ImGui.InputTextWithHint("##gw-form-input"u8, hint, ref text, MaxFormTextLength);
                }

                break;
        }

        PopInputStyle();
        ImGui.PopFont();
        keyboardFocused = ImGui.IsItemFocused() && ImGui.GetIO().NavVisible;
        ref var motion = ref MotionFor(id);
        Drive(ref motion.Value, ImGui.IsItemActive() ? 1f : 0f, look.FastSpring);
        focus = motion.Value.Current;
        return changed;
    }

    private static bool Check<TValue>(ref FormState.Field field, FormInput kind, string text, int whole, float number, FieldRule<TValue>? rule)
    {
        if (rule is null)
        {
            field.Checked = false;
            field.Valid = true;
            field.Error = null;
            return true;
        }

        var bits = kind == FormInput.Number ? BitConverter.SingleToInt32Bits(number) : whole;
        if (field.Checked && ReferenceEquals(field.CheckedRule, rule) && SameValue(ref field, kind, text, bits))
        {
            return field.Valid;
        }

        field.Checked = true;
        field.CheckedRule = rule;
        field.CheckedText = kind == FormInput.Text ? text : null;
        field.CheckedNumber = bits;
        field.Valid = Run(rule, kind, text, whole, number, out field.Error);
        if (field.Valid)
        {
            field.Error = null;
        }

        return field.Valid;
    }

    private static bool SameValue(ref FormState.Field field, FormInput kind, string text, long bits)
    {
        if (kind != FormInput.Text)
        {
            return field.CheckedNumber == bits;
        }

        if (ReferenceEquals(field.CheckedText, text))
        {
            return true;
        }

        if (!string.Equals(field.CheckedText, text, StringComparison.Ordinal))
        {
            return false;
        }

        field.CheckedText = text;
        return true;
    }

    private static bool Run<TValue>(FieldRule<TValue> rule, FormInput kind, string text, int whole, float number, out string? error)
    {
        switch (rule)
        {
            case FieldRule<string> textRule when kind == FormInput.Text:
                return textRule(in text, out error);
            case FieldRule<int> wholeRule when kind == FormInput.Whole:
                return wholeRule(in whole, out error);
            case FieldRule<float> numberRule when kind == FormInput.Number:
                return numberRule(in number, out error);
            default:
                error = null;
                return true;
        }
    }

    private static void DrawFormBorder(ImDrawListPtr drawList, Look look, Rect box, Corners radius, float focus, bool alert, bool disabled)
    {
        var amount = Math.Clamp(focus, 0f, 1f);
        var color = alert ? look.Destructive : Color.Lerp(Accessible.Separator(look), look.Accent, amount);
        var thickness = Px(FieldBorderThickness + (FieldFocusBorderThickness - FieldBorderThickness) * amount);
        Paint.Stroke(drawList, box, radius, look.CornerStyle, Dimmed(color, disabled), thickness);
    }

    private static float DrawFormLine(ImDrawListPtr drawList, Look look, float scale, Vector2 origin, float width, ReadOnlySpan<char> help, ReadOnlySpan<char> error, bool showsError, bool disabled)
    {
        var lineHeight = TextPaint.LineHeight(TextRole.Footnote, look, scale);
        var message = showsError && !error.IsEmpty ? error : help;
        var textLeft = origin.X;
        if (showsError)
        {
            var glyphSize = look.Type.ScaledSize(TextRole.Footnote) * scale;
            TextPaint.Icon(drawList, new Vector2(origin.X + glyphSize * 0.5f, origin.Y + lineHeight * 0.5f), FormErrorGlyph, glyphSize, Dimmed(look.Destructive, disabled), look);
            textLeft += glyphSize + Px(look.SpaceExtraSmall);
        }

        if (message.IsEmpty)
        {
            return lineHeight;
        }

        var textWidth = MathF.Max(1f, origin.X + width - textLeft);
        var ink = Dimmed(showsError ? look.Destructive : look.SecondaryLabel, disabled);
        var used = TextPaint.DrawWrapped(drawList, Rect.FromSize(new Vector2(textLeft, origin.Y), new Vector2(textWidth, lineHeight)), message, TextRole.Footnote, ink, look, scale);
        return MathF.Max(lineHeight, used);
    }
}

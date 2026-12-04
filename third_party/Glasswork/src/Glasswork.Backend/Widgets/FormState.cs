using System;

namespace Glasswork.Backend;

/// <summary>
/// What one form remembers between frames: each field's last error, whether it was left after an edit, whether any
/// field changed, and whether errors show. Keep one per form, beside the values it edits, and pass it to
/// <see cref="Gw.BeginForm"/> every frame. Fields are keyed by their ImGui id inside the form, so two fields with the
/// same label need "##" suffixes, as ImGui's own do.
/// </summary>
public sealed class FormState
{
    private const int InitialFields = 8;

    private Field[] fields = new Field[InitialFields];
    private int count;
    private int passFrame = -1;
    private int errorsThisPass;
    private int errorsLastPass;
    private bool dirty;

    /// <summary>True when no field reported an error on the last frame the form was drawn; true before the first.</summary>
    public bool IsValid => errorsLastPass == 0;

    /// <summary>True when a field's value changed through an edit since the form was created, <see cref="MarkClean"/> or <see cref="Reset"/>.</summary>
    public bool IsDirty => dirty;

    /// <summary>
    /// Whether every field shows its error. A field shows its own once it was left after an edit; a press of
    /// <see cref="Gw.FormSubmit"/> on an invalid form turns this on, and setting it shows them all at once.
    /// </summary>
    public bool ShowErrors { get; set; }

    /// <summary>The fields the form has seen.</summary>
    internal int FieldCount => count;

    /// <summary>Errors the fields drawn so far this frame reported.</summary>
    internal int ErrorsThisPass => errorsThisPass;

    /// <summary>Forgets that fields changed, after the values were saved.</summary>
    public void MarkClean() => dirty = false;

    /// <summary>Forgets every field's error and touched state, the dirty flag and <see cref="ShowErrors"/>; the rules run again the next time each field is drawn.</summary>
    public void Reset()
    {
        Array.Clear(fields, 0, count);
        count = 0;
        dirty = false;
        ShowErrors = false;
        errorsThisPass = 0;
        errorsLastPass = 0;
    }

    /// <summary>Starts this frame's pass over the fields; a second call in the same frame continues it.</summary>
    internal void BeginPass(int frame)
    {
        if (frame == passFrame)
        {
            return;
        }

        passFrame = frame;
        errorsThisPass = 0;
    }

    /// <summary>Ends the pass, so <see cref="IsValid"/> reads what this frame's fields reported.</summary>
    internal void EndPass() => errorsLastPass = errorsThisPass;

    /// <summary>Counts a field's error in this frame's pass.</summary>
    internal void ReportError() => errorsThisPass++;

    /// <summary>Records that a field's value changed through an edit.</summary>
    internal void MarkDirty() => dirty = true;

    /// <summary>The field keyed by <paramref name="id"/>, created on first sight. The reference stays valid until the next call.</summary>
    internal ref Field FieldFor(uint id)
    {
        for (var index = 0; index < count; index++)
        {
            if (fields[index].Id == id)
            {
                return ref fields[index];
            }
        }

        if (count == fields.Length)
        {
            Array.Resize(ref fields, count * 2);
        }

        fields[count] = new Field { Id = id };
        count++;
        return ref fields[count - 1];
    }

    /// <summary>One field's memory: the error its rule returned for the value it last checked, and whether it was left after an edit.</summary>
    internal struct Field
    {
        /// <summary>The field's ImGui id.</summary>
        public uint Id;

        /// <summary>The rule has run for <see cref="CheckedText"/> or <see cref="CheckedNumber"/>.</summary>
        public bool Checked;

        /// <summary>The rule's verdict for the checked value.</summary>
        public bool Valid;

        /// <summary>The message the rule returned with it, or null.</summary>
        public string? Error;

        /// <summary>The field was left after an edit, so its error shows.</summary>
        public bool Touched;

        /// <summary>The text the rule last checked.</summary>
        public string? CheckedText;

        /// <summary>The bits of the number the rule last checked.</summary>
        public long CheckedNumber;

        /// <summary>The rule that last ran, so a different rule runs again.</summary>
        public Delegate? CheckedRule;
    }
}

using System;

namespace Glasswork.Backend;

internal struct ContentToastEntry
{
    public char[] Text;
    public int Length;
    public ToastKind Kind;
    public float Duration;
    public float Age;
    public int SlotTarget;
    public bool Leaving;
    public SpringValue Appear;
    public SpringValue Slot;

    public readonly ReadOnlySpan<char> Span => Text.AsSpan(0, Length);

    public readonly bool IsGone => Leaving && Appear.IsSettled;
}

internal sealed class ContentToastQueue
{
    public const int DefaultCapacity = 6;
    public const int MaxTextLength = 200;

    private readonly ContentToastEntry[] entries;
    private int count;

    public ContentToastQueue(int capacity = DefaultCapacity, int maxTextLength = MaxTextLength)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "The queue needs room for at least one toast.");
        }

        if (maxTextLength <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxTextLength), "A toast needs room for at least one character.");
        }

        entries = new ContentToastEntry[capacity];
        for (var index = 0; index < capacity; index++)
        {
            entries[index].Text = new char[maxTextLength];
        }
    }

    public int Count => count;

    public int Capacity => entries.Length;

    public ref readonly ContentToastEntry this[int index]
    {
        get
        {
            if ((uint)index >= (uint)count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return ref entries[index];
        }
    }

    public void Add(ReadOnlySpan<char> text, ToastKind kind, float seconds)
    {
        if (count == entries.Length)
        {
            RemoveAt(0);
        }

        ref var entry = ref entries[count];
        var length = Math.Min(text.Length, entry.Text.Length);
        text[..length].CopyTo(entry.Text);
        entry.Length = length;
        entry.Kind = kind;
        entry.Duration = MathF.Max(0f, seconds);
        entry.Age = 0f;
        entry.SlotTarget = 0;
        entry.Leaving = false;
        entry.Appear = default;
        entry.Slot = default;
        count++;
        AssignSlots();
    }

    public void Advance(float deltaSeconds, SpringSpec spring, bool reduceMotion)
    {
        for (var index = 0; index < count; index++)
        {
            ref var entry = ref entries[index];
            entry.Age += deltaSeconds;
            if (!entry.Leaving && entry.Age >= entry.Duration)
            {
                entry.Leaving = true;
            }
        }

        AssignSlots();
        for (var index = 0; index < count; index++)
        {
            ref var entry = ref entries[index];
            Gw.Drive(ref entry.Appear, entry.Leaving ? 0f : 1f, spring, deltaSeconds, reduceMotion);
            Gw.Drive(ref entry.Slot, entry.SlotTarget, spring, deltaSeconds, reduceMotion);
        }

        for (var index = count - 1; index >= 0; index--)
        {
            if (entries[index].IsGone)
            {
                RemoveAt(index);
            }
        }
    }

    private void AssignSlots()
    {
        var slot = 0;
        for (var index = count - 1; index >= 0; index--)
        {
            if (entries[index].Leaving)
            {
                continue;
            }

            entries[index].SlotTarget = slot;
            slot++;
        }
    }

    private void RemoveAt(int index)
    {
        var buffer = entries[index].Text;
        for (var position = index; position < count - 1; position++)
        {
            entries[position] = entries[position + 1];
        }

        count--;
        entries[count] = default;
        entries[count].Text = buffer;
    }
}

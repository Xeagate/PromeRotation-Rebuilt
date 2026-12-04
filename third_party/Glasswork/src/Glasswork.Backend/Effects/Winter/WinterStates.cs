using System;
using Glasswork.Effects;

namespace Glasswork.Backend.Effects;

internal sealed class SnowState
{
    public SnowField? Field;
    public SnowSpec Spec;
    public Rect Area;
    public int SteppedFrame = int.MinValue;
    public float Opacity = 1f;
}

internal sealed class LedgeState
{
    public SnowLedges? Ledges;
    public int SteppedFrame = int.MinValue;
    public int Hovered = -1;
    public float Opacity = 1f;
}

internal sealed class FrostState
{
    public FrostField? Field;
    public int SteppedFrame = int.MinValue;
}

internal sealed class FireworksState
{
    public Fireworks? Show;
    public int SteppedFrame = int.MinValue;
    public float Opacity = 1f;
}

// The winter widgets' state under their ImGui ids: a window holds a handful, so a linear scan of the ids beats hashing
// them, and an id not drawn for a while is forgotten.
internal sealed class WinterStates<TState>
    where TState : class
{
    private const int InitialCapacity = 4;

    private uint[] keys = new uint[InitialCapacity];
    private TState?[] states = new TState?[InitialCapacity];
    private int[] lastFrames = new int[InitialCapacity];
    private int count;

    public TState? Find(uint id)
    {
        var found = IndexOf(id);
        return found >= 0 ? states[found] : null;
    }

    public TState? Touch(uint id, int frame)
    {
        var found = IndexOf(id);
        if (found < 0)
        {
            return null;
        }

        lastFrames[found] = frame;
        return states[found];
    }

    public TState Add(uint id, int frame, TState state)
    {
        if (count == keys.Length)
        {
            Array.Resize(ref keys, count * 2);
            Array.Resize(ref states, count * 2);
            Array.Resize(ref lastFrames, count * 2);
        }

        keys[count] = id;
        states[count] = state;
        lastFrames[count] = frame;
        count++;
        return state;
    }

    public void Sweep(int frame, int keepFrames)
    {
        var index = 0;
        while (index < count)
        {
            if (frame - lastFrames[index] <= keepFrames)
            {
                index++;
                continue;
            }

            count--;
            keys[index] = keys[count];
            states[index] = states[count];
            lastFrames[index] = lastFrames[count];
            states[count] = null;
        }
    }

    private int IndexOf(uint id)
    {
        for (var index = 0; index < count; index++)
        {
            if (keys[index] == id)
            {
                return index;
            }
        }

        return -1;
    }
}

using System;
using Glasswork.Effects;

namespace Glasswork.Backend;

internal struct ParticleEmitter
{
    public ParticleSystem? System;
    public int LastFrame;
    public int SteppedFrame;
    public float Opacity;
    public bool WasActive;
}

internal sealed class ParticleEmitters
{
    // A window holds a handful of emitters, so a linear scan of their ids beats hashing them.
    private const int InitialCapacity = 8;

    private uint[] keys = new uint[InitialCapacity];
    private ParticleEmitter[] entries = new ParticleEmitter[InitialCapacity];
    private int count;

    public int Count => count;

    public ref ParticleEmitter Get(uint id, int frame)
    {
        var found = IndexOf(id);
        if (found >= 0)
        {
            entries[found].LastFrame = frame;
            return ref entries[found];
        }

        if (count == keys.Length)
        {
            Array.Resize(ref keys, count * 2);
            Array.Resize(ref entries, count * 2);
        }

        keys[count] = id;
        entries[count] = new ParticleEmitter { LastFrame = frame, SteppedFrame = int.MinValue };
        return ref entries[count++];
    }

    public ParticleSystem? Find(uint id)
    {
        var found = IndexOf(id);
        return found >= 0 ? entries[found].System : null;
    }

    public float OpacityOf(uint id)
    {
        var found = IndexOf(id);
        return found >= 0 ? entries[found].Opacity : 0f;
    }

    public void Sweep(int frame, int keepFrames)
    {
        var index = 0;
        while (index < count)
        {
            if (frame - entries[index].LastFrame <= keepFrames)
            {
                index++;
                continue;
            }

            count--;
            keys[index] = keys[count];
            entries[index] = entries[count];
            entries[count] = default;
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

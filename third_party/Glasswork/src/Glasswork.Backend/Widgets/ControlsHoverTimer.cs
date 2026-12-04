using System;
using System.Numerics;

namespace Glasswork.Backend;

internal struct ControlsHoverTimer
{
    private uint key;
    private int frame;
    private float seconds;

    public static uint Key(Vector2 min, Vector2 max) => (uint)HashCode.Combine(min.X, min.Y, max.X, max.Y);

    public float Advance(bool hovered, uint itemKey, int frameIndex, float deltaSeconds)
    {
        if (!hovered)
        {
            if (key == itemKey)
            {
                Reset();
            }

            return -1f;
        }

        var continuing = key == itemKey && frameIndex - frame <= 1;
        if (!continuing)
        {
            seconds = 0f;
        }
        else if (frameIndex != frame)
        {
            seconds += MathF.Max(0f, deltaSeconds);
        }

        key = itemKey;
        frame = frameIndex;
        return seconds;
    }

    private void Reset()
    {
        key = 0;
        frame = 0;
        seconds = 0f;
    }
}

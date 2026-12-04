namespace Glasswork.Backend;

internal sealed class AnonymousOrdinals
{
    public const int WindowCapacity = 16;

    private readonly uint[] windows = new uint[WindowCapacity];
    private readonly int[] counts = new int[WindowCapacity];
    private int frame = -1;
    private int used;
    private int reuse;

    public int Next(int frameIndex, uint windowId)
    {
        if (frame != frameIndex)
        {
            frame = frameIndex;
            used = 0;
            reuse = 0;
        }

        for (var slot = 0; slot < used; slot++)
        {
            if (windows[slot] == windowId)
            {
                return ++counts[slot];
            }
        }

        var target = used;
        if (used < WindowCapacity)
        {
            used++;
        }
        else
        {
            target = reuse;
            reuse = (reuse + 1) % WindowCapacity;
        }

        windows[target] = windowId;
        counts[target] = 1;
        return 1;
    }
}

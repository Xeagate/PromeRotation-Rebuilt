namespace Glasswork.Backend;

internal sealed class IdOrdinals
{
    public const int InitialCapacity = 64;

    private uint[] ids = new uint[InitialCapacity];
    private int[] counts = new int[InitialCapacity];
    private int[] stamps = new int[InitialCapacity];
    private int frame;
    private int stamp;
    private int used;

    public int Capacity => ids.Length;

    public int Next(int frameIndex, uint id)
    {
        if (frame != frameIndex || stamp == 0)
        {
            frame = frameIndex;
            stamp++;
            used = 0;
        }

        if ((used + 1) * 2 > ids.Length)
        {
            Grow();
        }

        var mask = ids.Length - 1;
        var slot = (int)(id & (uint)mask);
        while (stamps[slot] == stamp)
        {
            if (ids[slot] == id)
            {
                return ++counts[slot];
            }

            slot = (slot + 1) & mask;
        }

        stamps[slot] = stamp;
        ids[slot] = id;
        counts[slot] = 1;
        used++;
        return 1;
    }

    private void Grow()
    {
        var oldIds = ids;
        var oldCounts = counts;
        var oldStamps = stamps;
        var capacity = oldIds.Length * 2;
        ids = new uint[capacity];
        counts = new int[capacity];
        stamps = new int[capacity];
        var mask = capacity - 1;
        for (var index = 0; index < oldIds.Length; index++)
        {
            if (oldStamps[index] != stamp)
            {
                continue;
            }

            var slot = (int)(oldIds[index] & (uint)mask);
            while (stamps[slot] == stamp)
            {
                slot = (slot + 1) & mask;
            }

            stamps[slot] = stamp;
            ids[slot] = oldIds[index];
            counts[slot] = oldCounts[index];
        }
    }
}

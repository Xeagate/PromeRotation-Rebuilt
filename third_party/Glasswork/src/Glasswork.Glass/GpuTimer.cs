using System;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;

namespace Glasswork.Glass;

/// <summary>
/// Times GPU work with timestamp queries kept in a ring and read two frames late without flushing, so measuring
/// never stalls the frame. Wrap each glass draw in <see cref="BeforeDraw"/> and <see cref="AfterDraw"/>.
/// </summary>
public sealed unsafe class GpuTimer : IDisposable
{
    /// <summary>The most draws one frame can measure; later draws in the frame are left untimed.</summary>
    public const int MaxDraws = 64;

    private const int RingSize = 4;
    private const int CollectDelayFrames = 2;
    private const uint DoNotFlush = (uint)D3D11_ASYNC_GETDATA_FLAG.D3D11_ASYNC_GETDATA_DONOTFLUSH;

    private readonly ID3D11DeviceContext* context;
    private readonly ID3D11Query*[] disjointQueries = new ID3D11Query*[RingSize];
    private readonly ID3D11Query*[] startQueries = new ID3D11Query*[RingSize * MaxDraws];
    private readonly ID3D11Query*[] endQueries = new ID3D11Query*[RingSize * MaxDraws];
    private readonly int[] drawCounts = new int[RingSize];
    private readonly double[] drawMilliseconds = new double[MaxDraws];
    private long frame = -1;
    private long oldestPending;
    private int currentDraws;
    private bool frameOpen;
    private bool disposed;

    /// <summary>Creates the timer on a device and its immediate context.</summary>
    public GpuTimer(ID3D11Device* device, ID3D11DeviceContext* context)
    {
        if (device == null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        if (context == null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        this.context = context;
        context->AddRef();
        try
        {
            for (var slot = 0; slot < RingSize; slot++)
            {
                disjointQueries[slot] = CreateQuery(device, D3D11_QUERY.D3D11_QUERY_TIMESTAMP_DISJOINT);
            }

            for (var index = 0; index < startQueries.Length; index++)
            {
                startQueries[index] = CreateQuery(device, D3D11_QUERY.D3D11_QUERY_TIMESTAMP);
                endQueries[index] = CreateQuery(device, D3D11_QUERY.D3D11_QUERY_TIMESTAMP);
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>GPU milliseconds spent in the measured draws of the most recent frame that has results.</summary>
    public double LastMilliseconds { get; private set; }

    /// <summary>How many draws that frame measured.</summary>
    public int LastDraws { get; private set; }

    /// <summary>GPU milliseconds of one draw of the most recent frame that has results, by the order of its <see cref="BeforeDraw"/> call.</summary>
    public double DrawMilliseconds(int drawIndex)
    {
        if (drawIndex < 0 || drawIndex >= LastDraws)
        {
            throw new ArgumentOutOfRangeException(nameof(drawIndex));
        }

        return drawMilliseconds[drawIndex];
    }

    /// <summary>How many collected frames were dropped because the GPU clock was disjoint across them.</summary>
    public int DisjointFrames { get; private set; }

    /// <summary>How many closed frames still wait for the GPU before their timings can be read.</summary>
    public int PendingFrames => frame < 0 ? 0 : (int)(frame - oldestPending + (frameOpen ? 0 : 1));

    /// <summary>Starts a frame: closes the previous one if it is still open, collects every frame old enough to be read, and opens the disjoint query.</summary>
    public void BeginFrame()
    {
        ThrowIfDisposed();
        EndFrame();
        frame++;
        Collect();
        if (frame - oldestPending >= RingSize)
        {
            oldestPending = frame - RingSize + 1;
        }

        var slot = (int)(frame % RingSize);
        context->Begin((ID3D11Asynchronous*)disjointQueries[slot]);
        currentDraws = 0;
        frameOpen = true;
    }

    /// <summary>Closes the frame right after its last draw, so the measured span excludes the idle time before the next frame. Optional: <see cref="BeginFrame"/> closes a frame that was left open.</summary>
    public void EndFrame()
    {
        ThrowIfDisposed();
        if (!frameOpen)
        {
            return;
        }

        var slot = (int)(frame % RingSize);
        context->End((ID3D11Asynchronous*)disjointQueries[slot]);
        drawCounts[slot] = currentDraws;
        frameOpen = false;
    }

    /// <summary>Stamps the start of one measured draw.</summary>
    public void BeforeDraw()
    {
        ThrowIfDisposed();
        if (!frameOpen || currentDraws >= MaxDraws)
        {
            return;
        }

        var slot = (int)(frame % RingSize);
        context->End((ID3D11Asynchronous*)startQueries[slot * MaxDraws + currentDraws]);
    }

    /// <summary>Stamps the end of one measured draw.</summary>
    public void AfterDraw()
    {
        ThrowIfDisposed();
        if (!frameOpen || currentDraws >= MaxDraws)
        {
            return;
        }

        var slot = (int)(frame % RingSize);
        context->End((ID3D11Asynchronous*)endQueries[slot * MaxDraws + currentDraws]);
        currentDraws++;
    }

    /// <summary>
    /// Releases the disjoint, start and end queries and lets go of the context it was created on; a frame still open
    /// is never read. Dispose it after the last <see cref="EndFrame"/> and before the context and the device are
    /// released.
    /// </summary>
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        for (var slot = 0; slot < RingSize; slot++)
        {
            ReleaseQuery(ref disjointQueries[slot]);
        }

        for (var index = 0; index < startQueries.Length; index++)
        {
            ReleaseQuery(ref startQueries[index]);
            ReleaseQuery(ref endQueries[index]);
        }

        context->Release();
    }

    private static ID3D11Query* CreateQuery(ID3D11Device* device, D3D11_QUERY kind)
    {
        var description = new D3D11_QUERY_DESC { Query = kind, MiscFlags = 0 };
        ID3D11Query* query = null;
        var result = device->CreateQuery(&description, &query);
        if (result.FAILED)
        {
            throw new InvalidOperationException($"Direct3D could not create a {kind} query (0x{result.Value:X8}).");
        }

        return query;
    }

    private static void ReleaseQuery(ref ID3D11Query* query)
    {
        if (query == null)
        {
            return;
        }

        query->Release();
        query = null;
    }

    private void Collect()
    {
        while (oldestPending <= frame - CollectDelayFrames)
        {
            var slot = (int)(oldestPending % RingSize);
            D3D11_QUERY_DATA_TIMESTAMP_DISJOINT disjoint;
            var result = context->GetData((ID3D11Asynchronous*)disjointQueries[slot], &disjoint,
                (uint)sizeof(D3D11_QUERY_DATA_TIMESTAMP_DISJOINT), DoNotFlush);
            if (result.Value != S.S_OK)
            {
                return;
            }

            if (disjoint.Disjoint != 0 || disjoint.Frequency == 0)
            {
                DisjointFrames++;
            }
            else if (!ReadFrame(slot, disjoint.Frequency))
            {
                return;
            }

            oldestPending++;
        }
    }

    private bool ReadFrame(int slot, ulong frequency)
    {
        var count = drawCounts[slot];
        var total = 0.0;
        for (var draw = 0; draw < count; draw++)
        {
            var queryIndex = slot * MaxDraws + draw;
            if (!TryReadTimestamp(startQueries[queryIndex], out var start) || !TryReadTimestamp(endQueries[queryIndex], out var end))
            {
                return false;
            }

            var milliseconds = end >= start ? (end - start) * 1000.0 / frequency : 0.0;
            drawMilliseconds[draw] = milliseconds;
            total += milliseconds;
        }

        LastMilliseconds = total;
        LastDraws = count;
        return true;
    }

    private bool TryReadTimestamp(ID3D11Query* query, out ulong value)
    {
        ulong data = 0;
        var result = context->GetData((ID3D11Asynchronous*)query, &data, sizeof(ulong), DoNotFlush);
        value = data;
        return result.Value == S.S_OK;
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(disposed, this);
}

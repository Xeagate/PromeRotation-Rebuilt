using System;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

internal interface ITableClipperSource
{
    int DisplayStart { get; }

    int DisplayEnd { get; }

    void Begin(int count, float itemHeight);

    bool Step();
}

internal enum TableClipperPhase : byte
{
    Waiting,
    Running,
    Finished,
}

internal struct ImGuiClipperSource : ITableClipperSource
{
    private ImGuiListClipper clipper;

    public readonly int DisplayStart => clipper.DisplayStart;

    public readonly int DisplayEnd => clipper.DisplayEnd;

    public void Begin(int count, float itemHeight) => clipper.Begin(count, itemHeight);

    public bool Step() => clipper.Step();
}

internal static class TableClipping
{
    // ImGui keeps a pointer to the clipper from Begin until its last Step, so Begin waits for the first Step, when the
    // clipper sits where it will stay, and nothing touches the clipper again after it ended.
    public static bool Step<TSource>(ref TSource source, ref TableClipperPhase phase, int rowCount, float rowHeight, out int firstRow, out int lastRowExclusive)
        where TSource : struct, ITableClipperSource
    {
        firstRow = 0;
        lastRowExclusive = 0;
        if (phase == TableClipperPhase.Finished || rowCount <= 0)
        {
            phase = TableClipperPhase.Finished;
            return false;
        }

        if (phase == TableClipperPhase.Waiting)
        {
            source.Begin(rowCount, rowHeight);
            phase = TableClipperPhase.Running;
        }

        while (source.Step())
        {
            var first = Math.Clamp(source.DisplayStart, 0, rowCount);
            var last = Math.Clamp(source.DisplayEnd, first, rowCount);
            if (last > first)
            {
                firstRow = first;
                lastRowExclusive = last;
                return true;
            }
        }

        phase = TableClipperPhase.Finished;
        return false;
    }
}

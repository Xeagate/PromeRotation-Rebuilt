using System;

namespace Glasswork.Backend;

internal struct TableFrame
{
    public GwTableFlags Flags;
    public uint MemoryKey;
    public int ColumnCount;
    public int DeclaredColumns;
    public ulong NumericMask;
    public float RowHeight;
    public float RowTop;
    public int RowIndex;
    public bool InRow;
    public bool RowIdPushed;
    public int NextCell;
    public int MeasuredColumn;
    public float CellTop;
    public bool CellVisible;

    public readonly bool Has(GwTableFlags flag) => (Flags & flag) != 0;
}

internal sealed class TableStack
{
    public const int MaxDepth = 4;

    private readonly TableFrame[] frames = new TableFrame[MaxDepth];
    private readonly uint[][] columnKeys = new uint[MaxDepth][];
    private int depth;

    public TableStack()
    {
        for (var index = 0; index < MaxDepth; index++)
        {
            columnKeys[index] = new uint[TableLayout.MaxColumns];
        }
    }

    public bool IsEmpty => depth == 0;

    public bool IsFull => depth >= MaxDepth;

    public ref TableFrame Current => ref frames[depth - 1];

    public Span<uint> CurrentColumnKeys => columnKeys[depth - 1];

    public ref TableFrame Push()
    {
        frames[depth] = default;
        depth++;
        return ref frames[depth - 1];
    }

    public void Pop()
    {
        if (depth > 0)
        {
            depth--;
        }
    }
}

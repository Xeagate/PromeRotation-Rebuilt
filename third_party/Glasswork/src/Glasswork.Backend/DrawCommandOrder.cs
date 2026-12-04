using System;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

// Moves a block of commands earlier in one draw list, so it renders before the commands it passes. ImGui keeps a list's
// commands in index order, each one starting where the one before it ends, and keeps appending to the last command or
// merges a fresh one into its predecessor; rotating the index data along with the commands keeps that order, so the
// trailing command stays last and contiguous with its new predecessor, and a renderer that walks the indices in command
// order draws the same as one that reads each command's offsets.
internal static unsafe class DrawCommandOrder
{
    public static int OpenBlock(ImDrawListPtr drawList)
    {
        ref var commands = ref drawList.CmdBuffer;
        if (commands.Size == 0 || commands[commands.Size - 1].ElemCount > 0)
        {
            drawList.AddDrawCmd();
        }

        return drawList.CmdBuffer.Size - 1;
    }

    public static void CloseBlock(ImDrawListPtr drawList, int first)
    {
        ref var commands = ref drawList.CmdBuffer;
        var trailing = commands.Size - 1;
        if (trailing >= first && commands[trailing].ElemCount > 0)
        {
            drawList.AddDrawCmd();
        }
    }

    public static bool TryMoveBefore(ImDrawListPtr drawList, int destination, int first, out uint passedElements)
    {
        passedElements = 0;
        var list = drawList.Handle;
        var trailing = list->CmdBuffer.Size - 1;
        if (list->Splitter.Count > 1 || destination < 0 || destination > first || first >= trailing)
        {
            return false;
        }

        var commands = list->CmdBuffer.Data;
        if (!IsContiguous(commands, destination, trailing) || commands[trailing].IdxOffset > (uint)list->IdxBuffer.Size)
        {
            return false;
        }

        var start = commands[destination].IdxOffset;
        var split = commands[first].IdxOffset;
        var end = commands[trailing].IdxOffset;
        passedElements = split - start;
        if (destination == first)
        {
            return true;
        }

        Rotate(new Span<ImDrawCmd>(commands + destination, trailing - destination), first - destination);
        Rotate(new Span<ushort>(list->IdxBuffer.Data + start, (int)(end - start)), (int)passedElements);
        var offset = start;
        for (var command = destination; command < trailing; command++)
        {
            commands[command].IdxOffset = offset;
            offset += commands[command].ElemCount;
        }

        return true;
    }

    private static bool IsContiguous(ImDrawCmd* commands, int first, int last)
    {
        for (var command = first; command < last; command++)
        {
            if (commands[command].IdxOffset + commands[command].ElemCount != commands[command + 1].IdxOffset)
            {
                return false;
            }
        }

        return true;
    }

    private static void Rotate<T>(Span<T> items, int passed)
    {
        items[..passed].Reverse();
        items[passed..].Reverse();
        items.Reverse();
    }
}

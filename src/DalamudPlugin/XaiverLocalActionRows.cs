using System.Collections.Generic;
using XaiverRotation.Engine;
using GameAction = Lumina.Excel.Sheets.Action;

namespace Xaiver.Dalamud;

internal static class XaiverLocalActionRows
{
    internal static IEnumerable<GameAction> KnownPveRows()
    {
        var sheet = Plugin.DataManager.GetExcelSheet<GameAction>();
        foreach (var id in XaiverPveActionIdentity.RowIds)
        {
            if (sheet.TryGetRow(id, out var row) && Key(row) is not null)
                yield return row;
        }
    }

    // The client string is a display fallback only, never a rotation key.
    internal static string DisplayName(GameAction row) => UiZhTw.Label(Key(row) ?? row.Name.ToString());

    internal static string? Key(GameAction row) => XaiverPveActionIdentity.Resolve(
        row.RowId, row.ClassJob.RowId, row.ClassJobCategory.RowId, row.IsPvP, row.IsRoleAction);
}

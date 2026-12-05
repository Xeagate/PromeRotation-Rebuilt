using System;
using System.Threading;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Hooking;
using FFXIVClientStructs.FFXIV.Client.Game;
using XaiverRotation.Engine;
using GameAction = Lumina.Excel.Sheets.Action;

namespace Xaiver.Dalamud;

/// <summary>Use the normal hotbar path for eligible manual macro skill requests.</summary>
internal sealed unsafe class XaiverManualMacroQueue : IDisposable
{
    private Hook<ActionManager.Delegates.UseAction>? hook;
    private bool active;
    private bool loggedContextError;

    internal bool SetEnabled(bool enabled)
    {
        if (!enabled)
        {
            Volatile.Write(ref active, false);
            hook?.Disable();
            return true;
        }
        try
        {
            hook ??= Plugin.Interop.HookFromAddress<ActionManager.Delegates.UseAction>(
                ActionManager.Addresses.UseAction.Value, OnUseAction);
            hook.Enable();
            Volatile.Write(ref active, true);
            return true;
        }
        catch (Exception ex)
        {
            Volatile.Write(ref active, false);
            Plugin.Log.Error(ex, "無法啟用手動技能巨集排隊；將保留原生操作。");
            return false;
        }
    }

    private bool OnUseAction(ActionManager* manager, ActionType type, uint id, ulong targetId,
        uint extraParam, ActionManager.UseActionMode mode, uint comboRouteId, bool* outAreaTargeted)
    {
        var original = hook!.Original;
        if (Volatile.Read(ref active) && manager != null && mode == ActionManager.UseActionMode.Macro &&
            type == ActionType.Action && id != 0 && !manager->ActionQueued)
        {
            try
            {
                var playablePve = Plugin.ClientState.IsLoggedIn && !Plugin.ClientState.IsPvP &&
                    !Plugin.Condition[ConditionFlag.BetweenAreas] && !Plugin.Condition[ConditionFlag.BetweenAreas51] &&
                    !Plugin.Condition[ConditionFlag.Unconscious] &&
                    Plugin.ObjectTable.LocalPlayer is { CurrentHp: > 0 };
                if (playablePve && Plugin.DataManager.GetExcelSheet<GameAction>().TryGetRow(id, out var row) &&
                    XaiverManualMacroQueuePolicy.Allows(true, playablePve, true,
                        row.IsPlayerAction && !row.IsPvP && !row.TargetArea, id, manager->ActionQueued))
                    mode = ActionManager.UseActionMode.None;
            }
            catch (Exception ex)
            {
                // A missing or changing client context must not swallow a manual input.
                if (!loggedContextError)
                {
                    loggedContextError = true;
                    Plugin.Log.Warning(ex, "無法確認手動巨集的技能資料；此輸入保留原生操作。");
                }
            }
        }

        // No manual queue write, additional submission, retry, lock change or target rewrite.
        return original(manager, type, id, targetId, extraParam, mode, comboRouteId, outAreaTargeted);
    }

    public void Dispose()
    {
        Volatile.Write(ref active, false);
        hook?.Dispose();
        hook = null;
    }
}

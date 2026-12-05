namespace XaiverRotation.Engine;

public enum XaiverOpenerPreviewRisk { None, MissingGcd, OverlappingLock, WouldClipGcd, ShortCycleLimit }

public readonly record struct XaiverOpenerPreviewRow(XaiverOpenerAction Action, long? GcdEnd,
    bool EndEstimated, XaiverOpenerPreviewRisk Risk);

/// <summary>Offline timing projection; never checks or writes native game state.</summary>
public static class XaiverOpenerPreview
{
    public static IReadOnlyList<XaiverOpenerPreviewRow> Build(IReadOnlyList<XaiverOpenerAction> actions, int assumedGcdMs)
    {
        var gcds = actions.Where(a => a.Kind == XaiverOpenerActionKind.Gcd && a.At >= 0)
            .OrderBy(a => a.At).ToArray();
        var bySlot = gcds.GroupBy(a => a.Slot).ToDictionary(g => g.Key, g => g.First());
        var used = new Dictionary<int, (int Count, long AvailableAt)>();
        var fallback = Math.Clamp(assumedGcdMs, 1000, 3500);
        const int projectedLockMs = 650;
        var result = new List<XaiverOpenerPreviewRow>(actions.Count);
        foreach (var action in actions.OrderBy(a => a.At))
        {
            if (action.At < 0 || action.Kind != XaiverOpenerActionKind.Ability)
            {
                result.Add(new(action, null, false, XaiverOpenerPreviewRisk.None));
                continue;
            }
            if (!bySlot.TryGetValue(action.Slot, out var gcd))
            {
                result.Add(new(action, null, false, XaiverOpenerPreviewRisk.MissingGcd));
                continue;
            }
            var nextGcd = gcds.FirstOrDefault(a => a.At > gcd.At);
            var estimated = nextGcd.Row == 0;
            var end = estimated ? gcd.At + fallback : nextGcd.At;
            var state = used.TryGetValue(action.Slot, out var previous)
                ? previous : (Count: 0, AvailableAt: gcd.At + projectedLockMs);
            var shortCycle = XaiverWeaveBudget.IsShortCycle((end - gcd.At) / 1000f);
            var budget = XaiverWeaveBudget.Check(state.Count, (end - action.At) / 1000f, shortCycle);
            var risk = state.Count >= (shortCycle ? 1 : 2)
                ? shortCycle ? XaiverOpenerPreviewRisk.ShortCycleLimit : XaiverOpenerPreviewRisk.WouldClipGcd
                : action.At < state.AvailableAt ? XaiverOpenerPreviewRisk.OverlappingLock
                : budget == XaiverWeaveCheck.Allowed ? XaiverOpenerPreviewRisk.None : XaiverOpenerPreviewRisk.WouldClipGcd;
            result.Add(new(action, end, estimated, risk));
            used[action.Slot] = (state.Count + 1, Math.Max(action.At, state.AvailableAt) + projectedLockMs);
        }
        return result;
    }
}

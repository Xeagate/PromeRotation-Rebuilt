using XaiverRotation.Engine;

namespace XaiverRotation.SmokeTests;

internal static class XaiverTimelineInspectionTests
{
    internal static void Run()
    {
        var ptl = XaiverTimelinePlan.Parse("""
        {"Anchors":[{"Guid":"a","Name":"開戰","Time":0,"Sync":{"Type":"InCombat"}},
          {"Guid":"b","Name":"讀條","Time":10,"Sync":{"Type":"CastStart","ActionId":601,"WindowBefore":1,"WindowAfter":2}},
          {"Guid":"end","Name":"結束","Time":20}],
          "Entries":[{"StartAnchorGuid":"b","Offset":0,"EntryGroup":{"Type":"action","Action":{"Type":"ShowHint","Text":"同步提示"}}}]}
        """);
        var journal = new XaiverTimelineJournal();
        ptl.Evaluate(11_000, [], journal.Record);
        ptl.Evaluate(11_005, [], journal.Record);
        if (journal.Snapshot().Single(x => x.Label == "讀條") is not { State: XaiverTimelineJournalState.WaitingForAnchor, ObservedAt: 11_000 })
            throw new Exception("Each unresolved anchor should report once until its state changes.");
        if (ptl.Evaluate(11_000, [new(601, 10_700)], journal.Record).Count != 1 ||
            journal.Snapshot().Single(x => x.Label == "讀條") is not
                { State: XaiverTimelineJournalState.Synced, PlannedAt: 10_000, ObservedAt: 10_700 })
            throw new Exception("The diagnostic must expose the same observed resync as cue playback.");
        journal.Clear();
        if (ptl.Evaluate(12_001, [], journal.Record).Count != 0 ||
            journal.Snapshot().Single(x => x.Label == "讀條").State != XaiverTimelineJournalState.AnchorMissed)
            throw new Exception("Expired anchor must show missed, never synthetic sync.");

        var playback = new XaiverTimelinePlayback();
        playback.Load(ptl);
        playback.Journal.Record(new("test", "測試", 0, 0, XaiverTimelineJournalState.Synced));
        if (!playback.Arm(new(10, 31, 27), false) || playback.Journal.Snapshot().Count != 0)
            throw new Exception("Each authorized attempt needs its own journal.");
        playback.Stop();
        if (playback.Journal.Snapshot().Single().State != XaiverTimelineJournalState.Cancelled)
            throw new Exception("Stop must preserve the last attempt's result for review.");

        var actions = new[] { Item(-3000), Gcd(0, 1), Ability(700, 1), Ability(1350, 1),
            Gcd(2500, 2), Ability(3200, 2), Ability(3900, 2), Gcd(4000, 3), Ability(6400, 3) };
        var preview = XaiverOpenerPreview.Build(actions, 2500);
        if (preview[0].Action.Kind != XaiverOpenerActionKind.Item ||
            preview[2].Risk != XaiverOpenerPreviewRisk.None || preview[3].Risk != XaiverOpenerPreviewRisk.None ||
            preview[6].Risk != XaiverOpenerPreviewRisk.ShortCycleLimit ||
            preview[^1] is not { EndEstimated: true, Risk: XaiverOpenerPreviewRisk.WouldClipGcd })
            throw new Exception("Offline preview missed the normal double weave, short cycle or final fallback cap.");
        var sequence = new XaiverOpenerSequence();
        sequence.Arm([Item(-3000), Gcd(0, 1), Ability(700, 1)]);
        var reasons = new List<XaiverTimelineJournalState>();
        if (sequence.Next(1000, true, 800, null, (_, _, reason, _) => reasons.Add(reason)) is not { Slot: 1, Kind: XaiverOpenerActionKind.Gcd })
            throw new Exception("Observed progress changed the actual action order.");
        sequence.Next(1200, true, 1250, null, (_, _, reason, _) => reasons.Add(reason));
        if (!reasons.Contains(XaiverTimelineJournalState.Expired) ||
            !reasons.Contains(XaiverTimelineJournalState.MissingGcd))
            throw new Exception("Skipped GCD-dependent actions need a reason.");
        var bounded = new XaiverTimelineJournal(2);
        foreach (var i in new[] { "a", "b", "c" }) bounded.Record(new(i, i, 0, 0, XaiverTimelineJournalState.Accepted));
        if (!bounded.Snapshot().Select(x => x.Key).SequenceEqual(new[] { "c", "b" }))
            throw new Exception("Journal cap or ordering changed.");
        Console.WriteLine("PASS: timed anchor observations, attempt isolation, skipped actions and offline weave preview.");
    }

    private static XaiverOpenerAction Item(long at) =>
        new(at, at + 900, 100, "爆發藥", XaiverOpenerActionKind.Item, true);
    private static XaiverOpenerAction Gcd(long at, int slot) =>
        new(at, at + 1200, 16498, "鑽頭", XaiverOpenerActionKind.Gcd, false, Slot: slot);
    private static XaiverOpenerAction Ability(long at, int slot) =>
        new(at, at + 600, 2874, "能力", XaiverOpenerActionKind.Ability, false, Slot: slot);
}

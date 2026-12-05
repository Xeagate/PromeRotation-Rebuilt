using XaiverRotation.Engine;

namespace XaiverRotation.SmokeTests;

internal static class XaiverCastSourceTests
{
    public static void Run()
    {
        const string ptl = """
            {
              "Anchors":[
                {"Guid":"start","Time":0,"Sync":{"Type":"InCombat"}},
                {"Guid":"cast","Name":"指定讀條","Time":10,"Sync":{"Type":"CastStart","ActionId":"601|602",__NPC__"WindowBefore":2,"WindowAfter":3}},
                {"Guid":"end","Time":30}],
              "Entries":[{"StartAnchorGuid":"cast","Offset":1,
                "EntryGroup":{"Type":"action","Action":{"Type":"ShowHint","Text":"讀條後提醒"}}}]
            }
            """;
        var plan = XaiverTimelinePlan.Parse(ptl.Replace("__NPC__", "\"NpcNameId\":701,", StringComparison.Ordinal));
        var journal = new XaiverTimelineJournal();
        XaiverTimelineCast[] casts = [new(601, 9000, 1001, 702), new(600, 9250, 1002, 701, false),
            new(601, 7900, 1002, 701, false), new(602, 11_000, 1002, 701, false)];
        if (!plan.WatchesCast(701, 601, selected: false) || !plan.WatchesCast(701, 602, selected: true) ||
            plan.WatchesCast(702, 601, selected: true) ||
            plan.Evaluate(15_000, casts, journal.Record).Single().At != 12_000)
            throw new Exception("Scoped anchor must match the NPC/action pair even without selection, but only inside the window.");
        var synced = journal.Snapshot().Single(x => x.Key == "anchor:1");
        if (synced.State != XaiverTimelineJournalState.Synced || synced.PlannedAt != 10_000 ||
            synced.ObservedAt != 11_000 || synced.Row != 602 ||
            !synced.Detail.Contains("預期來源：NPC 名稱 ID 701", StringComparison.Ordinal) ||
            !synced.Detail.Contains("實際來源：NPC 名稱 ID 701（未選取）", StringComparison.Ordinal))
            throw new Exception("Journal must distinguish a planned anchor from actual observed caster and onset.");

        journal.Clear();
        if (plan.Evaluate(14_000, casts.Take(3).ToArray(), journal.Record).Count != 0 ||
            journal.Snapshot().Single(x => x.Key == "anchor:1") is not
                { State: XaiverTimelineJournalState.AnchorMissed, ObservedAt: null })
            throw new Exception("Unmatched anchors must not report an observation.");

        var legacy = XaiverTimelinePlan.Parse(ptl.Replace("__NPC__", "", StringComparison.Ordinal));
        if (legacy.WatchedNpcCasts.Count != 0 || legacy.Evaluate(14_000, casts.Skip(1).ToArray()).Count != 0 ||
            legacy.Evaluate(14_000, casts).Single().At != 10_000)
            throw new Exception("The old unscoped rule must still match only events sampled on the selected hostile.");
        foreach (var invalid in new[] { "0", "-1", "null", "\"701\"", "701.2", "4294967296", "{}", "[]" })
        {
            try
            {
                XaiverTimelinePlan.Parse(ptl.Replace("__NPC__", $"\"NpcNameId\":{invalid},", StringComparison.Ordinal));
                throw new Exception("Invalid source scope must not silently broaden to every selected NPC: " + invalid);
            }
            catch (FormatException ex) when (ex.Message.Contains("NpcNameId", StringComparison.Ordinal)) { }
        }

        var tree = XaiverTimelinePlan.Parse("""
          {"Root":{"Name":"相容條件","Type":"serial","Children":[
            {"Type":"condition","Condition":{"Type":"CastStart","Params":{"ActionId":601,"NpcNameId":701}}},
            {"Type":"action","Action":{"Type":"ShowHint","Text":"符合指定 NPC"}},
            {"Type":"condition","Condition":{"Type":"CastStart","ActionId":601}},
            {"Type":"action","Action":{"Type":"ShowHint","Text":"符合已選取"}}]}}
          """);
        var playback = new XaiverTimelinePlayback();
        var context = new XaiverTimelineContext(1, 31, 50);
        playback.Load(tree);
        if (!playback.Arm(context, false)) throw new Exception("Could not arm source fixture.");
        playback.Observe(context, true, 1_000);
        playback.Observe(context, true, 2_000);
        playback.RecordCast(601, 1_750, 222, 702, false);
        playback.Process();
        if (playback.Recent.Count != 0)
            throw new Exception("An unselected NPC with the wrong stable ID must not satisfy the legacy tree.");
        playback.RecordCast(601, 1_800, 111, 701, false);
        playback.Process();
        if (playback.Recent.Count != 1 || playback.Recent.Single().At != 800)
            throw new Exception("Unselected matching cast must release only the scoped tree condition.");
        playback.RecordCast(601, 1_850, 111, 701, true);
        playback.Process();
        if (playback.Recent.Count != 2 || playback.Recent.Any(x => x.At != 800))
            throw new Exception("Selecting a matching caster mid-cast must promote, not duplicate or move, the original onset.");
        if (playback.Journal.Snapshot().Count(x => x.State == XaiverTimelineJournalState.Synced) != 2)
            throw new Exception("Legacy conditions must also journal actual observations.");
    }
}

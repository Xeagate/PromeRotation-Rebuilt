using System.Text.Json;
using XaiverRotation.Engine;

namespace XaiverRotation.SmokeTests;

internal static class XaiverDiagnosticsExportTests
{
    internal static void Run()
    {
        var trace = new XaiverRotationDiagnostics(3);
        trace.Record(new(31, XaiverDecisionStage.Candidate, XaiverDecisionReason.SkillDisabled, 16498, 0, "", 10));
        trace.Record(new(31, XaiverDecisionStage.Candidate, XaiverDecisionReason.SkillDisabled, 16498, 0, "", 11));
        trace.Record(new(31, XaiverDecisionStage.Submission, XaiverDecisionReason.NativeRejected, 16498, 0, "", 12));
        trace.Record(new(31, XaiverDecisionStage.Submission, XaiverDecisionReason.Accepted, 2874, 0, "", 13));
        if (trace.Snapshot(31).Count != 3 ||
            !trace.Snapshot(31).Select(x => x.Reason).SequenceEqual(new[] { XaiverDecisionReason.Accepted,
                XaiverDecisionReason.NativeRejected, XaiverDecisionReason.SkillDisabled }))
            throw new Exception("Candidate rejection must be distinct from native submission and deduplicated.");
        trace.Record(new(24, XaiverDecisionStage.RotationGate, XaiverDecisionReason.TargetUnavailable, 0, 0, "", 14));
        if (trace.Snapshot(31).Count != 2 || trace.Snapshot(24).Count != 1 || trace.Snapshot(30).Count != 0)
            throw new Exception("Per-job isolation or capacity is incorrect.");

        var sample = new[] {
            new XaiverTimelineJournalEntry("anchor:0", "同步", 2000, 2250, XaiverTimelineJournalState.Synced),
            new XaiverTimelineJournalEntry("step:0", "爆發藥", -3000, -2650, XaiverTimelineJournalState.Accepted, "", 987),
            new XaiverTimelineJournalEntry("step:1", "鑽頭", 0, null, XaiverTimelineJournalState.WaitingForTime, "", 16498)
        };
        using var json = JsonDocument.Parse(XaiverTimelineExport.Serialize("結構驗證", 31, 55, sample));
        var root = json.RootElement;
        var e = root.GetProperty("entries");
        if (root.GetProperty("format").GetString() != XaiverTimelineExport.Format ||
            root.GetProperty("schemaVersion").GetInt32() != 1 || root.GetProperty("acceptanceMeansHit").GetBoolean() ||
            root.GetProperty("plan").GetProperty("jobId").GetInt32() != 31 ||
            e[0].GetProperty("observedAt").GetInt32() != 2250 || e[0].GetProperty("rowId").ValueKind != JsonValueKind.Null ||
            e[1].GetProperty("plannedAt").GetInt32() != -3000 || e[1].GetProperty("state").GetString() != "accepted" ||
            e[1].GetProperty("rowId").GetInt32() != 987 || e[2].GetProperty("observedAt").ValueKind != JsonValueKind.Null)
            throw new Exception("Export changed signed time, unknown observation, row identity or acceptance semantics.");
        if (root.TryGetProperty("actorId", out _) || root.TryGetProperty("characterName", out _))
            throw new Exception("Do not export player identity.");
        Console.WriteLine("PASS: job diagnostic isolation, submission outcomes, and timeline JSON snapshot.");
    }
}

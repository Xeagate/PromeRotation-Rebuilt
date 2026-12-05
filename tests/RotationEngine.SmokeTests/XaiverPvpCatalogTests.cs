using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverPvpCatalogTests
{
    public static void Run()
    {
        var jobs = XaiverPvpCatalog.Jobs;
        if (jobs.Count != 21 || jobs.Select(x => x.JobRow).Distinct().Count() != 21 ||
            jobs.Select(x => x.Code).Distinct().Count() != 21 ||
            !jobs.Select(x => (x.JobRow, x.Code)).ToHashSet()
                .SetEquals(XaiverRoleLab.Jobs.Select(x => (x.Row, x.Code))))
            throw new Exception("PvP reference profiles must cover exactly the standard 21 verified job rows.");

        var expected = new Dictionary<XaiverPvpRole, int>
        {
            [XaiverPvpRole.Tank] = 4,
            [XaiverPvpRole.Healer] = 4,
            [XaiverPvpRole.Melee] = 6,
            [XaiverPvpRole.PhysicalRanged] = 3,
            [XaiverPvpRole.MagicalRanged] = 4,
        };
        foreach (var (role, count) in expected)
            if (jobs.Count(x => x.Role == role) != count)
                throw new Exception($"Incorrect PvP reference role count: {role}.");

        foreach (var job in jobs)
        {
            var guide = new Uri(job.GuideUrl, UriKind.Absolute);
            if (guide.Scheme != "https" || guide.Host != "na.finalfantasyxiv.com" ||
                !guide.AbsolutePath.StartsWith("/jobguide/", StringComparison.Ordinal) || guide.Fragment != "#pvp" ||
                XaiverPvpCatalog.Inspect(job.JobRow, true) != new XaiverPvpInspection(XaiverPvpReadiness.ReferenceOnly, job) ||
                XaiverPvpCatalog.Inspect(job.JobRow, false) != new XaiverPvpInspection(XaiverPvpReadiness.OutsidePvp, job))
                throw new Exception($"PvP guide or read-only state is inconsistent for {job.Code}.");
        }

        if (XaiverPvpCatalog.Find(36) is not null || // Blue Mage
            XaiverPvpCatalog.Find(43) is not null || // Beastmaster
            XaiverPvpCatalog.Inspect(0, true) != new XaiverPvpInspection(XaiverPvpReadiness.UnsupportedJob, null))
            throw new Exception("Limited and unknown jobs must not gain PvP profiles.");

        var direct = new XaiverPvpActionEvidence(1, IsPvp: true, IsPlayerAction: true, ActionJobRow: 19);
        var category = direct with { ActionJobRow = 0, VerifiedJobCategoryMatch = true };
        var sharedTank = new XaiverPvpActionEvidence(2, IsPvp: true, IsPlayerAction: false,
            ActionJobRow: 0, VerifiedSharedRole: XaiverPvpRole.Tank);
        if (!XaiverPvpCatalog.AllowsAction(19, direct) ||
            !XaiverPvpCatalog.AllowsAction(19, category) ||
            !XaiverPvpCatalog.AllowsAction(21, sharedTank) ||
            XaiverPvpCatalog.AllowsAction(19, direct with { ActionRow = 0 }) ||
            XaiverPvpCatalog.AllowsAction(19, direct with { IsPvp = false }) ||
            XaiverPvpCatalog.AllowsAction(19, direct with { IsPlayerAction = false }) ||
            XaiverPvpCatalog.AllowsAction(19, direct with { ActionJobRow = 21, VerifiedJobCategoryMatch = true }) ||
            XaiverPvpCatalog.AllowsAction(19, category with { IsPlayerAction = false }) ||
            XaiverPvpCatalog.AllowsAction(19, category with { VerifiedJobCategoryMatch = false }) ||
            XaiverPvpCatalog.AllowsAction(24, sharedTank) ||
            XaiverPvpCatalog.AllowsAction(36, direct with { ActionJobRow = 36 }))
            throw new Exception("PvP action references must exclude invalid, PvE, other-role, and unverified rows.");
    }
}

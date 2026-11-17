using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverAcrFoundationTests
{
    public static void Run()
    {
        var registry = new XaiverAcrRegistry();
        if (registry.Jobs.Count != 21 || registry.Jobs.Select(job => job.Id).Distinct(StringComparer.Ordinal).Count() != 21)
            throw new Exception("Xaiver job catalog must contain 21 unique jobs.");
        if (registry.RegisteredRotationCount != 0)
            throw new Exception("The clean-room catalog must not claim unimplemented job rotations.");

        var snapshot = new CombatSnapshot(
            DateTimeOffset.UnixEpoch, "PLD", true, 0,
            new Dictionary<uint, ActionSnapshot>
            {
                [7] = new(7, true, true, 0, 1, 1, false)
            }, new HashSet<uint>(), new HashSet<uint>());
        var context = new RotationContext(snapshot, new Dictionary<string, bool>());
        var unimplemented = registry.Resolve(context);
        if (unimplemented.HasImplementation || unimplemented.Decision is not null)
            throw new Exception("An unimplemented job must not fabricate a rotation decision.");

        registry.Register("pld", _ => new RotationDecision(7, "Xaiver.Test", "Synthetic registry test."));
        var resolved = registry.Resolve(context);
        if (!resolved.HasImplementation || resolved.Decision?.ActionId != 7)
            throw new Exception("Xaiver registry did not resolve the synthetic test profile.");
        try
        {
            registry.Register("PLD", _ => null);
            throw new Exception("Duplicate job resolver registration was accepted.");
        }
        catch (InvalidOperationException) { }

        try
        {
            registry.Register("NOT_A_JOB", _ => null);
            throw new Exception("Unknown job resolver registration was accepted.");
        }
        catch (ArgumentOutOfRangeException) { }
    }
}

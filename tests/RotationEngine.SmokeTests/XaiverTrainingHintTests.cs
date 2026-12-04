using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverTrainingHintTests
{
    internal static void Run()
    {
        var hint = new XaiverTrainingHint();
        hint.BeginFrame();
        hint.Observe(0, "Invalid", 100);
        hint.Observe(9, "Fast Blade", 100);
        hint.Observe(15, "Riot Blade", 100);
        if (hint.Read(100)?.Row != 9 || hint.Read(99) is not null ||
            hint.Read(950)?.Name != "Fast Blade" || hint.Read(951) is not null)
            throw new Exception("Training hints must prefer the first admissible proposal and drop stale data.");
        hint.BeginFrame();
        hint.Observe(15, "Riot Blade", 200);
        if (hint.Read(200)?.Row != 15)
            throw new Exception("Training hint did not react to the next live frame.");
        hint.Clear();
        if (hint.Read(201) is not null)
            throw new Exception("Training hints survived session/target reset.");
    }
}

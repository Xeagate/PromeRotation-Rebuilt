using System.Numerics;
using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverPositionalTests
{
    public static void Run()
    {
        if (!XaiverPositional.PreferNinjaArmorCrush(0, XaiverEnemyArc.Rear) ||
            !XaiverPositional.PreferNinjaArmorCrush(3, XaiverEnemyArc.Flank) ||
            XaiverPositional.PreferNinjaArmorCrush(4, XaiverEnemyArc.Flank) ||
            XaiverPositional.PreferNinjaArmorCrush(2, XaiverEnemyArc.Rear))
            throw new Exception("Ninja must preserve Kazematoi while taking a legal flank.");
        if (XaiverPositional.Classify(new(0, 3), 0, true, false) != XaiverEnemyArc.Front ||
            XaiverPositional.Classify(new(0, -3), 0, true, false) != XaiverEnemyArc.Rear ||
            XaiverPositional.Classify(new(3, 0), 0, true, false) != XaiverEnemyArc.Flank ||
            XaiverPositional.Classify(new(-3, 0), 0, true, false) != XaiverEnemyArc.Flank ||
            XaiverPositional.Classify(new(3, 0), MathF.PI / 2, true, false) != XaiverEnemyArc.Front ||
            XaiverPositional.Classify(new(-3, 0), MathF.PI / 2, true, false) != XaiverEnemyArc.Rear)
            throw new Exception("Positionals must use the enemy's facing, with both left/right flanks recognized.");
        if (XaiverPositional.Classify(new(1, 1), 0, true, false) != XaiverEnemyArc.Unknown ||
            XaiverPositional.Classify(Vector2.Zero, 0, true, false) != XaiverEnemyArc.Unknown ||
            XaiverPositional.Classify(new(1, 0), float.NaN, true, false) != XaiverEnemyArc.Unknown ||
            XaiverPositional.Classify(new(1, 0), 0, null, false) != XaiverEnemyArc.Unknown ||
            XaiverPositional.Classify(new(1, 0), 0, false, false) != XaiverEnemyArc.Any ||
            XaiverPositional.Classify(new(1, 0), 0, true, true) != XaiverEnemyArc.Any)
            throw new Exception("Boundaries, missing/invalid data, and positional bypass must be distinguished.");
        if (XaiverPositional.NeedsTrueNorth(XaiverEnemyArc.Unknown, XaiverPositionalNeed.Flank) ||
            XaiverPositional.NeedsTrueNorth(XaiverEnemyArc.Any, XaiverPositionalNeed.Flank) ||
            XaiverPositional.NeedsTrueNorth(XaiverEnemyArc.Rear, XaiverPositionalNeed.Rear) ||
            XaiverPositional.NeedsTrueNorth(XaiverEnemyArc.Front, XaiverPositionalNeed.None) ||
            !XaiverPositional.NeedsTrueNorth(XaiverEnemyArc.Front, XaiverPositionalNeed.Rear) ||
            !XaiverPositional.NeedsTrueNorth(XaiverEnemyArc.Rear, XaiverPositionalNeed.Flank) ||
            XaiverPositional.ForAction("Kunai's Bane") != XaiverPositionalNeed.None ||
            XaiverPositional.ForAction("Executioner's Gallows") != XaiverPositionalNeed.Rear ||
            XaiverPositional.ForAction("Pouncing Coeurl") != XaiverPositionalNeed.Flank)
            throw new Exception("Only a confidently missed positional on a verified action may request True North.");
    }
}

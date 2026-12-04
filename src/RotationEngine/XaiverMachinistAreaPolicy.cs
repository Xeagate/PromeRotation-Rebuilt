using System.Numerics;

namespace PromeRotation.Rebuilt.Engine;

public static class XaiverMachinistAreaPolicy
{
    public static bool PreferAreaFiller(int engagedInCone) => engagedInCone >= 3;
    public static bool PreferAutoCrossbow(int engagedInCone) => engagedInCone >= 6;

    // A conservative geometric sample, not a prediction that the server will hit every target.
    // Restrict alternate candidates to facing the selected enemy and inside the tool's 12y reach.
    public static bool IsInSampleCone(Vector2 forward, Vector2 offset, float radius)
    {
        var range = offset.Length();
        var facing = forward.Length();
        if (!float.IsFinite(range) || !float.IsFinite(facing) || !float.IsFinite(radius) ||
            range - Math.Max(0, radius) > 12 || facing < .01f || range < .01f)
            return false;
        return Vector2.Dot(forward, offset) >= facing * range * .70710678f;
    }
}

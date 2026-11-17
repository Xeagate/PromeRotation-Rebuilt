namespace PromeRotation.Rebuilt.Spatial;

/// <summary>
/// A synthetic moving circular hazard with constant velocity. This is a planning
/// primitive only; callers provide the reference time and no live game data is read.
/// </summary>
public sealed record MovingCircleHazard
{
    public MovingCircleHazard(Vec2 centerAtReference, Vec2 velocityPerSecond, double radius, DateTimeOffset referenceTime)
    {
        if (!centerAtReference.IsFinite) throw new ArgumentOutOfRangeException(nameof(centerAtReference));
        if (!velocityPerSecond.IsFinite) throw new ArgumentOutOfRangeException(nameof(velocityPerSecond));
        if (!double.IsFinite(radius) || radius <= 0) throw new ArgumentOutOfRangeException(nameof(radius));
        CenterAtReference = centerAtReference;
        VelocityPerSecond = velocityPerSecond;
        Radius = radius;
        ReferenceTime = referenceTime;
    }

    public Vec2 CenterAtReference { get; }
    public Vec2 VelocityPerSecond { get; }
    public double Radius { get; }
    public DateTimeOffset ReferenceTime { get; }

    public CircleShape At(DateTimeOffset instant)
    {
        var seconds = (instant - ReferenceTime).TotalSeconds;
        var center = CenterAtReference + VelocityPerSecond * seconds;
        if (!center.IsFinite)
            throw new ArgumentOutOfRangeException(nameof(instant), "Predicted hazard position is outside the finite coordinate range.");
        return new CircleShape(center, Radius);
    }
}

/// <summary>Finds a safe point against moving circles predicted at a requested instant.</summary>
public sealed class MovingHazardPlanner
{
    private readonly SafeZonePlanner _planner = new();

    public SafePoint? FindBestPoint(
        ArenaBounds bounds,
        IEnumerable<MovingCircleHazard> hazards,
        DateTimeOffset at,
        double gridStep)
    {
        ArgumentNullException.ThrowIfNull(hazards);
        var predictedShapes = hazards.Select(hazard =>
        {
            ArgumentNullException.ThrowIfNull(hazard);
            return (IShape2D)hazard.At(at);
        }).ToArray();
        return _planner.FindBestPoint(bounds, predictedShapes, gridStep);
    }
}

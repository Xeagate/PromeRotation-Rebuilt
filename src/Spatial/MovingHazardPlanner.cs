namespace PromeRotation.Rebuilt.Spatial;

/// <summary>
/// A synthetic moving circular hazard with constant velocity. This is a planning
/// primitive only; callers provide the reference time and no live game data is read.
/// </summary>
public interface IMovingCircleHazard
{
    double Radius { get; }
    CircleShape At(DateTimeOffset instant);
    IReadOnlyList<DateTimeOffset> BreakpointsBetween(DateTimeOffset start, DateTimeOffset end);
}

public sealed record HazardWaypoint(DateTimeOffset At, Vec2 Center);

public sealed record MovingCircleHazard : IMovingCircleHazard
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

    public IReadOnlyList<DateTimeOffset> BreakpointsBetween(DateTimeOffset start, DateTimeOffset end) =>
        Array.Empty<DateTimeOffset>();

    public CircleShape At(DateTimeOffset instant)
    {
        var seconds = (instant - ReferenceTime).TotalSeconds;
        var center = CenterAtReference + VelocityPerSecond * seconds;
        if (!center.IsFinite)
            throw new ArgumentOutOfRangeException(nameof(instant), "Predicted hazard position is outside the finite coordinate range.");
        return new CircleShape(center, Radius);
    }
}


/// <summary>
/// Piecewise-linear circle trajectory defined by timestamped waypoints.
/// Before the first and after the last waypoint, the hazard remains at the
/// corresponding endpoint. This is a synthetic offline prediction model.
/// </summary>
public sealed class PiecewiseLinearCircleHazard : IMovingCircleHazard
{
    private readonly HazardWaypoint[] _waypoints;

    public PiecewiseLinearCircleHazard(IEnumerable<HazardWaypoint> waypoints, double radius)
    {
        ArgumentNullException.ThrowIfNull(waypoints);
        _waypoints = waypoints.ToArray();
        if (_waypoints.Length < 2 || _waypoints.Any(point => point is null || !point.Center.IsFinite))
            throw new ArgumentException("At least two finite hazard waypoints are required.", nameof(waypoints));
        for (var index = 1; index < _waypoints.Length; index++)
            if (_waypoints[index].At <= _waypoints[index - 1].At)
                throw new ArgumentException("Hazard waypoint timestamps must be strictly increasing.", nameof(waypoints));
        if (!double.IsFinite(radius) || radius <= 0)
            throw new ArgumentOutOfRangeException(nameof(radius));
        Radius = radius;
    }

    public double Radius { get; }

    public IReadOnlyList<DateTimeOffset> BreakpointsBetween(DateTimeOffset start, DateTimeOffset end) =>
        _waypoints.Where(point => point.At > start && point.At < end)
            .Select(point => point.At).ToArray();

    public CircleShape At(DateTimeOffset instant)
    {
        if (instant <= _waypoints[0].At)
            return new CircleShape(_waypoints[0].Center, Radius);
        if (instant >= _waypoints[^1].At)
            return new CircleShape(_waypoints[^1].Center, Radius);

        var upper = Array.BinarySearch(_waypoints, new HazardWaypoint(instant, default),
            Comparer<HazardWaypoint>.Create((left, right) => left.At.CompareTo(right.At)));
        if (upper >= 0)
            return new CircleShape(_waypoints[upper].Center, Radius);
        upper = ~upper;
        var first = _waypoints[upper - 1];
        var second = _waypoints[upper];
        var fraction = (instant - first.At).TotalSeconds / (second.At - first.At).TotalSeconds;
        var center = first.Center + (second.Center - first.Center) * fraction;
        return new CircleShape(center, Radius);
    }
}

/// <summary>Finds a safe point against moving circles predicted at a requested instant.</summary>
public sealed class MovingHazardPlanner
{
    private readonly SafeZonePlanner _planner = new();

    public SafePoint? FindBestPoint(
        ArenaBounds bounds,
        IEnumerable<IMovingCircleHazard> hazards,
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

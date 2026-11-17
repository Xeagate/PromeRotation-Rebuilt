namespace PromeRotation.Rebuilt.Spatial;

public readonly record struct Vec2(double X, double Y)
{
    public double Length => Math.Sqrt(X * X + Y * Y);
    public double DistanceTo(Vec2 other) => (this - other).Length;
    public static Vec2 operator +(Vec2 a, Vec2 b) => new(a.X + b.X, a.Y + b.Y);
    public static Vec2 operator -(Vec2 a, Vec2 b) => new(a.X - b.X, a.Y - b.Y);
    public static Vec2 operator *(Vec2 a, double scale) => new(a.X * scale, a.Y * scale);
    public bool IsFinite => double.IsFinite(X) && double.IsFinite(Y);
}

public interface IShape2D
{
    bool Contains(Vec2 point);
    /// <summary>Positive inside, zero on the boundary, negative outside.</summary>
    double Clearance(Vec2 point);
}

public sealed class CircleShape : IShape2D
{
    public CircleShape(Vec2 center, double radius)
    {
        if (!center.IsFinite || !double.IsFinite(radius) || radius <= 0) throw new ArgumentOutOfRangeException(nameof(radius));
        Center = center; Radius = radius;
    }
    public Vec2 Center { get; }
    public double Radius { get; }
    public double Clearance(Vec2 point) => Radius - Center.DistanceTo(point);
    public bool Contains(Vec2 point) => Clearance(point) >= 0;
}

public sealed class RectangleShape : IShape2D
{
    public RectangleShape(Vec2 center, double halfWidth, double halfHeight)
    {
        if (!center.IsFinite || !double.IsFinite(halfWidth) || !double.IsFinite(halfHeight) || halfWidth <= 0 || halfHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(halfWidth));
        Center = center; HalfWidth = halfWidth; HalfHeight = halfHeight;
    }
    public Vec2 Center { get; }
    public double HalfWidth { get; }
    public double HalfHeight { get; }
    public double Clearance(Vec2 p)
    {
        var dx = Math.Abs(p.X - Center.X) - HalfWidth;
        var dy = Math.Abs(p.Y - Center.Y) - HalfHeight;
        var outside = Math.Sqrt(Math.Pow(Math.Max(dx, 0), 2) + Math.Pow(Math.Max(dy, 0), 2));
        return outside > 0 ? -outside : -Math.Max(dx, dy);
    }
    public bool Contains(Vec2 point) => Clearance(point) >= 0;
}

public sealed class DonutShape : IShape2D
{
    public DonutShape(Vec2 center, double innerRadius, double outerRadius)
    {
        if (!center.IsFinite || !double.IsFinite(innerRadius) || !double.IsFinite(outerRadius) || innerRadius < 0 || outerRadius <= innerRadius)
            throw new ArgumentOutOfRangeException(nameof(outerRadius));
        Center = center; InnerRadius = innerRadius; OuterRadius = outerRadius;
    }
    public Vec2 Center { get; }
    public double InnerRadius { get; }
    public double OuterRadius { get; }
    public double Clearance(Vec2 point)
    {
        var d = Center.DistanceTo(point);
        return Math.Min(d - InnerRadius, OuterRadius - d);
    }
    public bool Contains(Vec2 point) => Clearance(point) >= 0;
}

public sealed class ConeShape : IShape2D
{
    public ConeShape(Vec2 origin, double directionRadians, double halfAngleRadians, double range)
    {
        if (!origin.IsFinite || !double.IsFinite(directionRadians) || !double.IsFinite(halfAngleRadians) ||
            !double.IsFinite(range) || halfAngleRadians <= 0 || halfAngleRadians > Math.PI || range <= 0)
            throw new ArgumentOutOfRangeException(nameof(range));
        Origin = origin; DirectionRadians = directionRadians; HalfAngleRadians = halfAngleRadians; Range = range;
    }
    public Vec2 Origin { get; }
    public double DirectionRadians { get; }
    public double HalfAngleRadians { get; }
    public double Range { get; }
    public double Clearance(Vec2 point)
    {
        var delta = point - Origin;
        var distance = delta.Length;
        if (distance == 0) return Range;
        var angle = Math.Atan2(delta.Y, delta.X);
        var difference = Math.Abs(Math.Atan2(Math.Sin(angle - DirectionRadians), Math.Cos(angle - DirectionRadians)));
        return Math.Min(Range - distance, (HalfAngleRadians - difference) * distance);
    }
    public bool Contains(Vec2 point) => Clearance(point) >= 0;
}

public sealed class PolygonShape : IShape2D
{
    private readonly Vec2[] _vertices;
    public PolygonShape(IEnumerable<Vec2> vertices)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        _vertices = vertices.ToArray();
        if (_vertices.Length < 3 || _vertices.Any(p => !p.IsFinite))
            throw new ArgumentException("A polygon requires at least three finite vertices.", nameof(vertices));
        var area2 = 0d;
        for (var i = 0; i < _vertices.Length; i++)
        {
            var a = _vertices[i]; var b = _vertices[(i + 1) % _vertices.Length];
            area2 += a.X * b.Y - b.X * a.Y;
        }
        if (Math.Abs(area2) < 1e-9) throw new ArgumentException("Polygon area must be non-zero.", nameof(vertices));
    }
    public IReadOnlyList<Vec2> Vertices => _vertices;
    public bool Contains(Vec2 point) => Clearance(point) >= 0;
    public double Clearance(Vec2 point)
    {
        var inside = false; var minDistance = double.PositiveInfinity;
        for (int i = 0, j = _vertices.Length - 1; i < _vertices.Length; j = i++)
        {
            var a = _vertices[j]; var b = _vertices[i];
            minDistance = Math.Min(minDistance, DistanceToSegment(point, a, b));
            if ((a.Y > point.Y) != (b.Y > point.Y) &&
                point.X < (b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
        }
        return inside ? minDistance : -minDistance;
    }
    private static double DistanceToSegment(Vec2 p, Vec2 a, Vec2 b)
    {
        var ab = b - a; var ap = p - a; var length2 = ab.X * ab.X + ab.Y * ab.Y;
        if (length2 == 0) return p.DistanceTo(a);
        var t = Math.Clamp((ap.X * ab.X + ap.Y * ab.Y) / length2, 0, 1);
        return p.DistanceTo(a + ab * t);
    }
}

public sealed class ArenaBounds
{
    public ArenaBounds(double minX, double minY, double maxX, double maxY)
    {
        if (!double.IsFinite(minX) || !double.IsFinite(minY) || !double.IsFinite(maxX) || !double.IsFinite(maxY) || maxX <= minX || maxY <= minY)
            throw new ArgumentOutOfRangeException(nameof(maxX));
        MinX = minX; MinY = minY; MaxX = maxX; MaxY = maxY;
    }
    public double MinX { get; }
    public double MinY { get; }
    public double MaxX { get; }
    public double MaxY { get; }
    public bool Contains(Vec2 p) => p.IsFinite && p.X >= MinX && p.X <= MaxX && p.Y >= MinY && p.Y <= MaxY;
    public double Clearance(Vec2 p) => Math.Min(Math.Min(p.X - MinX, MaxX - p.X), Math.Min(p.Y - MinY, MaxY - p.Y));
}

namespace PromeRotation.Rebuilt.Spatial;

public sealed record SafePoint(Vec2 Position, double Clearance);

/// <summary>Samples a synthetic arena grid and ranks points by their minimum hazard/boundary margin.</summary>
public sealed class SafeZonePlanner
{
    public SafePoint? FindBestPoint(ArenaBounds bounds, IEnumerable<IShape2D> hazards, double gridStep)
    {
        ArgumentNullException.ThrowIfNull(bounds);
        ArgumentNullException.ThrowIfNull(hazards);
        if (!double.IsFinite(gridStep) || gridStep <= 0) throw new ArgumentOutOfRangeException(nameof(gridStep));
        var shapes = hazards.ToArray();
        SafePoint? best = null;
        for (var y = bounds.MinY; y <= bounds.MaxY + 1e-9; y += gridStep)
        for (var x = bounds.MinX; x <= bounds.MaxX + 1e-9; x += gridStep)
        {
            var point = new Vec2(x, y);
            var margin = bounds.Clearance(point);
            foreach (var hazard in shapes)
            {
                if (hazard.Contains(point)) { margin = double.NegativeInfinity; break; }
                margin = Math.Min(margin, -hazard.Clearance(point));
            }
            if (!double.IsFinite(margin) || margin < 0) continue;
            if (best is null || margin > best.Clearance)
                best = new SafePoint(point, margin);
        }
        return best;
    }
}

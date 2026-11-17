namespace PromeRotation.Rebuilt.Spatial;

/// <summary>Offline A* path preview over a bounded grid; never issues movement commands.</summary>
public sealed class GridPathPlanner
{
    private readonly record struct Node(int X, int Y);
    private static readonly (int X, int Y)[] Neighbors =
    [
        (0,-1), (1,0), (0,1), (-1,0), (1,-1), (1,1), (-1,1), (-1,-1)
    ];

    public IReadOnlyList<Vec2>? FindPath(Vec2 start, Vec2 goal, ArenaBounds bounds, IEnumerable<IShape2D> obstacles, double cellSize)
    {
        ArgumentNullException.ThrowIfNull(bounds);
        ArgumentNullException.ThrowIfNull(obstacles);
        if (!start.IsFinite || !goal.IsFinite || !double.IsFinite(cellSize) || cellSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(cellSize));
        if (!bounds.Contains(start) || !bounds.Contains(goal)) return null;
        var blocked = obstacles.ToArray();
        var maxX = (int)Math.Floor((bounds.MaxX - bounds.MinX) / cellSize);
        var maxY = (int)Math.Floor((bounds.MaxY - bounds.MinY) / cellSize);
        Node ToNode(Vec2 p) => new(
            Math.Clamp((int)Math.Round((p.X - bounds.MinX) / cellSize), 0, maxX),
            Math.Clamp((int)Math.Round((p.Y - bounds.MinY) / cellSize), 0, maxY));
        Vec2 ToPoint(Node n) => new(bounds.MinX + n.X * cellSize, bounds.MinY + n.Y * cellSize);
        bool Walkable(Node n)
        {
            if (n.X < 0 || n.Y < 0 || n.X > maxX || n.Y > maxY) return false;
            var p = ToPoint(n);
            return bounds.Contains(p) && blocked.All(shape => !shape.Contains(p));
        }
        var source = ToNode(start); var target = ToNode(goal);
        if (!Walkable(source) || !Walkable(target)) return null;
        var open = new PriorityQueue<Node, (double Score, long Sequence)>();
        var cameFrom = new Dictionary<Node, Node>();
        var cost = new Dictionary<Node, double> { [source] = 0 };
        long sequence = 0;
        open.Enqueue(source, (Heuristic(source, target), sequence++));
        while (open.TryDequeue(out var current, out _))
        {
            if (current == target)
            {
                var path = new List<Vec2> { ToPoint(target) };
                while (cameFrom.TryGetValue(current, out var previous))
                {
                    current = previous;
                    path.Add(ToPoint(current));
                }
                path.Reverse();
                return path.AsReadOnly();
            }
            foreach (var (dx, dy) in Neighbors)
            {
                var next = new Node(current.X + dx, current.Y + dy);
                if (!Walkable(next)) continue;
                if (dx != 0 && dy != 0 &&
                    (!Walkable(new Node(current.X + dx, current.Y)) || !Walkable(new Node(current.X, current.Y + dy))))
                    continue;
                var step = dx == 0 || dy == 0 ? 1d : Math.Sqrt(2);
                var tentative = cost[current] + step;
                if (cost.TryGetValue(next, out var known) && tentative >= known) continue;
                cost[next] = tentative; cameFrom[next] = current;
                open.Enqueue(next, (tentative + Heuristic(next, target), sequence++));
            }
        }
        return null;
    }

    private static double Heuristic(Node a, Node b)
    {
        var dx = Math.Abs(a.X - b.X); var dy = Math.Abs(a.Y - b.Y);
        return Math.Max(dx, dy) + (Math.Sqrt(2) - 1) * Math.Min(dx, dy);
    }
}

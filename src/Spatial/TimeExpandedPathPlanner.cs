namespace PromeRotation.Rebuilt.Spatial;

/// <summary>
/// Offline space-time A* preview. Each node represents a grid position at a
/// discrete time step. Moving hazards are checked continuously along each
/// transition using relative-motion circle collision tests. No movement is issued.
/// </summary>
public sealed class TimeExpandedPathPlanner
{
    private readonly record struct Node(int X, int Y, int Step);
    private static readonly (int X, int Y)[] Moves =
    [
        (0, -1), (1, 0), (0, 1), (-1, 0),
        (1, -1), (1, 1), (-1, 1), (-1, -1),
        (0, 0) // waiting is a valid temporal action
    ];

    public IReadOnlyList<Vec2>? FindPath(
        Vec2 start,
        Vec2 goal,
        ArenaBounds bounds,
        IEnumerable<IShape2D> staticObstacles,
        IEnumerable<IMovingCircleHazard> movingHazards,
        DateTimeOffset startAt,
        double cellSize,
        TimeSpan timeStep,
        int maxSteps)
    {
        ArgumentNullException.ThrowIfNull(bounds);
        ArgumentNullException.ThrowIfNull(staticObstacles);
        ArgumentNullException.ThrowIfNull(movingHazards);
        if (!start.IsFinite || !goal.IsFinite || !double.IsFinite(cellSize) || cellSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(cellSize));
        if (timeStep <= TimeSpan.Zero || !double.IsFinite(timeStep.TotalSeconds))
            throw new ArgumentOutOfRangeException(nameof(timeStep));
        if (maxSteps < 1 || maxSteps > 10000)
            throw new ArgumentOutOfRangeException(nameof(maxSteps));
        if (!bounds.Contains(start) || !bounds.Contains(goal)) return null;

        var obstacles = staticObstacles.ToArray();
        var hazards = movingHazards.ToArray();
        if (obstacles.Any(item => item is null) || hazards.Any(item => item is null))
            throw new ArgumentException("Obstacle collections cannot contain null entries.");

        var maxX = (int)Math.Floor((bounds.MaxX - bounds.MinX) / cellSize);
        var maxY = (int)Math.Floor((bounds.MaxY - bounds.MinY) / cellSize);
        Node ToNode(Vec2 point) => new(
            Math.Clamp((int)Math.Round((point.X - bounds.MinX) / cellSize), 0, maxX),
            Math.Clamp((int)Math.Round((point.Y - bounds.MinY) / cellSize), 0, maxY), 0);
        Vec2 ToPoint(Node node) => new(bounds.MinX + node.X * cellSize, bounds.MinY + node.Y * cellSize);
        bool StaticWalkable(Vec2 point) =>
            bounds.Contains(point) && obstacles.All(shape => !shape.Contains(point));

        var sourceBase = ToNode(start);
        var targetBase = ToNode(goal);
        var sourcePoint = ToPoint(sourceBase);
        var targetPoint = ToPoint(targetBase);
        if (!StaticWalkable(sourcePoint) || !StaticWalkable(targetPoint)) return null;
        // The initial state is part of the route too; do not allow an already
        // occupied hazard position to be treated as a valid starting node.
        if (hazards.Any(hazard => hazard.At(startAt).Contains(sourcePoint))) return null;

        var source = sourceBase with { Step = 0 };
        bool TransitionSafe(Vec2 from, Vec2 to, int fromStep)
        {
            if (!StaticWalkable(to)) return false;
            var intervalStart = startAt + TimeSpan.FromTicks(timeStep.Ticks * (long)fromStep);
            var intervalEnd = intervalStart + timeStep;
            foreach (var hazard in hazards)
            {
                var times = new List<DateTimeOffset> { intervalStart };
                times.AddRange(hazard.BreakpointsBetween(intervalStart, intervalEnd)
                    .Where(time => time > intervalStart && time < intervalEnd)
                    .Distinct()
                    .OrderBy(time => time));
                times.Add(intervalEnd);
                for (var index = 0; index < times.Count - 1; index++)
                {
                    var firstTime = times[index];
                    var secondTime = times[index + 1];
                    var firstFraction = (firstTime - intervalStart).TotalSeconds / timeStep.TotalSeconds;
                    var secondFraction = (secondTime - intervalStart).TotalSeconds / timeStep.TotalSeconds;
                    var playerFirst = from + (to - from) * firstFraction;
                    var playerSecond = from + (to - from) * secondFraction;
                    var hazardFirst = hazard.At(firstTime).Center;
                    var hazardSecond = hazard.At(secondTime).Center;
                    if (MovingCircleIntersectsSegment(
                        playerFirst, playerSecond, hazardFirst, hazardSecond, hazard.Radius))
                        return false;
                }
            }
            return true;
        }

        var open = new PriorityQueue<Node, (double Score, long Sequence)>();
        var cameFrom = new Dictionary<Node, Node>();
        var cost = new Dictionary<Node, double> { [source] = 0 };
        long sequence = 0;
        open.Enqueue(source, (Heuristic(sourcePoint, targetPoint) / cellSize, sequence++));

        while (open.TryDequeue(out var current, out _))
        {
            var currentPoint = ToPoint(current);
            if (current.X == targetBase.X && current.Y == targetBase.Y)
            {
                var path = new List<Vec2> { currentPoint };
                while (cameFrom.TryGetValue(current, out var previous))
                {
                    current = previous;
                    path.Add(ToPoint(current));
                }
                path.Reverse();
                return path.AsReadOnly();
            }
            if (current.Step >= maxSteps) continue;

            foreach (var (dx, dy) in Moves)
            {
                var next = new Node(current.X + dx, current.Y + dy, current.Step + 1);
                if (next.X < 0 || next.Y < 0 || next.X > maxX || next.Y > maxY) continue;
                var nextPoint = ToPoint(next);
                if (dx != 0 && dy != 0 &&
                    (!StaticWalkable(ToPoint(new Node(current.X + dx, current.Y, current.Step))) ||
                     !StaticWalkable(ToPoint(new Node(current.X, current.Y + dy, current.Step)))))
                    continue;
                if (!TransitionSafe(currentPoint, nextPoint, current.Step)) continue;

                var stepCost = dx == 0 && dy == 0 ? 1.25 : dx == 0 || dy == 0 ? 1d : Math.Sqrt(2);
                var tentative = cost[current] + stepCost;
                if (cost.TryGetValue(next, out var known) && tentative >= known) continue;
                cost[next] = tentative;
                cameFrom[next] = current;
                open.Enqueue(next, (tentative + Heuristic(nextPoint, targetPoint) / cellSize, sequence++));
            }
        }
        return null;
    }

    private static bool MovingCircleIntersectsSegment(
        Vec2 playerStart,
        Vec2 playerEnd,
        Vec2 hazardStart,
        Vec2 hazardEnd,
        double radius)
    {
        var relativeStart = playerStart - hazardStart;
        var relativeDelta = (playerEnd - playerStart) - (hazardEnd - hazardStart);
        var lengthSquared = relativeDelta.X * relativeDelta.X + relativeDelta.Y * relativeDelta.Y;
        var t = lengthSquared <= 1e-18
            ? 0
            : Math.Clamp(-(relativeStart.X * relativeDelta.X + relativeStart.Y * relativeDelta.Y) / lengthSquared, 0, 1);
        var closest = relativeStart + relativeDelta * t;
        return closest.X * closest.X + closest.Y * closest.Y <= radius * radius;
    }

    private static double Heuristic(Vec2 from, Vec2 to)
    {
        var dx = Math.Abs(from.X - to.X);
        var dy = Math.Abs(from.Y - to.Y);
        var diagonal = Math.Min(dx, dy);
        return Math.Max(dx, dy) + (Math.Sqrt(2) - 1) * diagonal;
    }
}

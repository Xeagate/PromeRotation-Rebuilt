using System;
using System.Numerics;

namespace Glasswork.Effects;

/// <summary>
/// Frost on a pane as a grid of nodes, each with a cover from 0 to 1 that a painter turns into vertex alpha: no blur,
/// no texture. When the field is made, the grid grows a tree of fern-like paths in from the edges (a shortest-path
/// tree over randomly weighted steps, rooted on the edges and cheaper toward the corners), and frost only ever grows
/// along it: a node frosts once the node it grows from has, so frost creeps in from the edges, runs ahead along the
/// branches and fills between them after, and a wiped patch heals from its rim inward along the same ferns. Nodes on
/// paths that many others grow through are veins, which a painter draws brighter than the haze between them.
/// Everything is sized in the constructor; nothing allocates afterwards. Draw thread only.
/// </summary>
public sealed class FrostField
{
    /// <summary>The most nodes a field holds; a finer cell size over a larger pane is coarsened to fit.</summary>
    public const int MaximumNodes = 24576;

    private const float DefaultReach = 0.6f;
    private const float InnerShare = 0.35f;
    private const float ReadyShare = 0.6f;
    private const float CornerBias = 0.55f;
    private const float StepFloor = 0.35f;
    private const float VeinReachBonus = 0.25f;
    private const float VeinStart = 4f;
    private const float NodesPerFullVein = 40f;
    private const float FullVeinMinimum = 24f;
    private const float FullVeinMaximum = 400f;
    private const float Diagonal = 1.4142135f;

    private readonly float[] cover;
    private readonly float[] veins;
    private readonly float[] arrival;
    private readonly float[] targets;
    private readonly float[] steps;
    private readonly int[] parents;
    private readonly int[] order;
    private float targetsReach = float.NaN;

    /// <summary>
    /// Grows the frost's paths over a pane of <paramref name="size"/> pixels with nodes about
    /// <paramref name="cellSize"/> pixels apart (coarsened to stay within <see cref="MaximumNodes"/>), the paths' shape
    /// seeded by <paramref name="seed"/>. The pane starts clear. This runs a shortest-path search over the grid, a few
    /// milliseconds for a window-sized pane, so make a field once per pane size.
    /// </summary>
    public FrostField(Vector2 size, float cellSize, uint seed = 1)
    {
        Size = Vector2.Max(size, Vector2.One);
        var cell = MathF.Max(float.IsFinite(cellSize) ? cellSize : 1f, 1f);
        var cellsAcross = Size / cell;
        var nodes = (cellsAcross.X + 1f) * (cellsAcross.Y + 1f);
        if (nodes > MaximumNodes)
        {
            cell *= MathF.Sqrt(nodes / MaximumNodes);
        }

        Columns = Math.Max((int)MathF.Round(Size.X / cell) + 1, 2);
        Rows = Math.Max((int)MathF.Round(Size.Y / cell) + 1, 2);
        while (Columns * Rows > MaximumNodes)
        {
            Columns = Math.Max(Columns - 1, 2);
            Rows = Math.Max(Rows - 1, 2);
        }

        Spacing = new Vector2(Size.X / (Columns - 1), Size.Y / (Rows - 1));
        var total = Columns * Rows;
        cover = new float[total];
        veins = new float[total];
        arrival = new float[total];
        targets = new float[total];
        steps = new float[total];
        parents = new int[total];
        order = new int[total];
        GrowPaths(seed);
    }

    /// <summary>The pane's size in pixels.</summary>
    public Vector2 Size { get; }

    /// <summary>Nodes across.</summary>
    public int Columns { get; }

    /// <summary>Nodes down.</summary>
    public int Rows { get; }

    /// <summary>Pixels between neighbouring nodes across and down; node (column, row) sits at <c>(column, row) * Spacing</c>.</summary>
    public Vector2 Spacing { get; }

    /// <summary>Each node's frost now, 0 (clear) to 1, in rows from the top left.</summary>
    public ReadOnlySpan<float> Cover => cover;

    /// <summary>Each node's vein weight, 0 for the haze between ferns to 1 on a main stem, in rows from the top left.</summary>
    public ReadOnlySpan<float> Veins => veins;

    /// <summary>The mean cover over every node, 0 to 1.</summary>
    public float Coverage
    {
        get
        {
            var sum = 0f;
            for (var node = 0; node < cover.Length; node++)
            {
                sum += cover[node];
            }

            return sum / cover.Length;
        }
    }

    /// <summary>
    /// Grows the frost by <paramref name="deltaSeconds"/>: every node whose parent on its fern path holds at least
    /// three fifths of its own frost (or that sits on the edge) frosts toward its target at one cover per
    /// <paramref name="growSeconds"/>, faster along the path's cheap steps and slower across its dear ones, so the
    /// front runs ahead in fingers. A node's target is 1 near the edges, easing to 0 at <paramref name="reach"/>
    /// (a share of half the shorter side, veins reaching a quarter further), so the middle stays clear. Nodes over
    /// their target thaw down to it at the same pace.
    /// </summary>
    public void Grow(float deltaSeconds, float growSeconds, float reach)
    {
        if (!(deltaSeconds > 0f))
        {
            return;
        }

        var step = deltaSeconds / MathF.Max(float.IsFinite(growSeconds) ? growSeconds : 1f, 0.01f);
        Targets(reach);
        for (var position = 0; position < order.Length; position++)
        {
            var node = order[position];
            var target = targets[node];
            var current = cover[node];
            if (current > target)
            {
                cover[node] = MathF.Max(current - step, target);
                continue;
            }

            if (current >= target)
            {
                continue;
            }

            var parent = parents[node];
            if (parent >= 0 && cover[parent] < ReadyShare * targets[parent])
            {
                continue;
            }

            cover[node] = MathF.Min(current + step / steps[node], target);
        }
    }

    /// <summary>
    /// Wipes the frost under a soft brush at <paramref name="point"/> (pixels from the pane's top left) of
    /// <paramref name="radius"/> pixels: each node's cover is multiplied by one less <paramref name="strength"/> (0 to 1)
    /// times the brush, full over the inner third and easing to nothing at the radius. Returns how much cover it took
    /// off, summed over the nodes.
    /// </summary>
    public float Wipe(Vector2 point, float radius, float strength)
    {
        if (!(radius > 0f) || !(strength > 0f))
        {
            return 0f;
        }

        var amount = Math.Clamp(strength, 0f, 1f);
        var firstColumn = Math.Max((int)MathF.Floor((point.X - radius) / Spacing.X), 0);
        var lastColumn = Math.Min((int)MathF.Ceiling((point.X + radius) / Spacing.X), Columns - 1);
        var firstRow = Math.Max((int)MathF.Floor((point.Y - radius) / Spacing.Y), 0);
        var lastRow = Math.Min((int)MathF.Ceiling((point.Y + radius) / Spacing.Y), Rows - 1);
        var inner = radius / 3f;
        var removed = 0f;
        for (var row = firstRow; row <= lastRow; row++)
        {
            for (var column = firstColumn; column <= lastColumn; column++)
            {
                var distance = Vector2.Distance(new Vector2(column * Spacing.X, row * Spacing.Y), point);
                if (distance >= radius)
                {
                    continue;
                }

                var brush = 1f - SmoothStep((distance - inner) / (radius - inner));
                var node = row * Columns + column;
                var taken = cover[node] * amount * brush;
                cover[node] -= taken;
                removed += taken;
            }
        }

        return removed;
    }

    /// <summary>Thaws every node toward clear by <paramref name="deltaSeconds"/> over <paramref name="seconds"/>, the way a layer that was switched off melts away.</summary>
    public void Melt(float deltaSeconds, float seconds)
    {
        if (!(deltaSeconds > 0f))
        {
            return;
        }

        var step = deltaSeconds / MathF.Max(seconds, 0.01f);
        for (var node = 0; node < cover.Length; node++)
        {
            cover[node] = MathF.Max(cover[node] - step, 0f);
        }
    }

    /// <summary>Frosts every node to <paramref name="share"/> of its target at <paramref name="reach"/> at once, for a pane that should start frozen over (1) or partly so.</summary>
    public void Fill(float reach, float share = 1f)
    {
        Targets(reach);
        var amount = Math.Clamp(float.IsFinite(share) ? share : 1f, 0f, 1f);
        for (var node = 0; node < cover.Length; node++)
        {
            cover[node] = targets[node] * amount;
        }
    }

    /// <summary>Clears every node.</summary>
    public void Clear() => Array.Clear(cover);

    internal int ParentOf(int node) => parents[node];

    internal float ArrivalOf(int node) => arrival[node];

    internal float TargetOf(int node, float reach)
    {
        Targets(reach);
        return targets[node];
    }

    private static float SmoothStep(float value)
    {
        var clamped = Math.Clamp(value, 0f, 1f);
        return clamped * clamped * (3f - 2f * clamped);
    }

    private void Targets(float reach)
    {
        var wanted = reach > 0f && float.IsFinite(reach) ? reach : DefaultReach;
        if (wanted == targetsReach)
        {
            return;
        }

        targetsReach = wanted;
        for (var node = 0; node < targets.Length; node++)
        {
            var share = arrival[node] * (1f - VeinReachBonus * veins[node]);
            targets[node] = 1f - SmoothStep((share - wanted * InnerShare) / (wanted * (1f - InnerShare)));
        }
    }

    // A multi-source shortest-path search from every edge node over the eight-neighbour grid, each step costing its
    // length times a random weight (an exponential draw over a floor), so the cheapest routes wander and branch like
    // frost ferns. Edge nodes start at a cost that grows with their distance from the nearest corner, so the corners
    // frost first and reach furthest. The search's pop order is the growth order; the arrival cost, as a share of half
    // the shorter side, is how deep in each node lies.
    private void GrowPaths(uint seed)
    {
        var total = cover.Length;
        var random = new ParticleRandom(seed);
        var weights = new float[total];
        for (var node = 0; node < total; node++)
        {
            weights[node] = StepFloor - MathF.Log(MathF.Max(random.NextFloat(), 1e-6f));
        }

        var heap = new FrostHeap(total * 8 + Columns * 2 + Rows * 2);
        Array.Fill(arrival, float.PositiveInfinity);
        Array.Fill(parents, -1);
        for (var row = 0; row < Rows; row++)
        {
            for (var column = 0; column < Columns; column++)
            {
                if (row != 0 && row != Rows - 1 && column != 0 && column != Columns - 1)
                {
                    continue;
                }

                var alongEdge = row == 0 || row == Rows - 1 ? Math.Min(column, Columns - 1 - column) : Math.Min(row, Rows - 1 - row);
                var start = CornerBias * alongEdge;
                var node = row * Columns + column;
                arrival[node] = start;
                heap.Push(start, node);
            }
        }

        var done = new bool[total];
        var popped = 0;
        while (heap.TryPop(out var cost, out var node))
        {
            if (done[node] || cost > arrival[node])
            {
                continue;
            }

            done[node] = true;
            order[popped++] = node;
            var column = node % Columns;
            var row = node / Columns;
            for (var rowStep = -1; rowStep <= 1; rowStep++)
            {
                for (var columnStep = -1; columnStep <= 1; columnStep++)
                {
                    var nextColumn = column + columnStep;
                    var nextRow = row + rowStep;
                    if ((rowStep == 0 && columnStep == 0) || nextColumn < 0 || nextRow < 0 || nextColumn >= Columns || nextRow >= Rows)
                    {
                        continue;
                    }

                    var next = nextRow * Columns + nextColumn;
                    var length = rowStep != 0 && columnStep != 0 ? Diagonal : 1f;
                    var candidate = cost + length * weights[next];
                    if (done[next] || candidate >= arrival[next])
                    {
                        continue;
                    }

                    arrival[next] = candidate;
                    parents[next] = node;
                    heap.Push(candidate, next);
                }
            }
        }

        var halfShort = MathF.Max(MathF.Min(Columns, Rows) * 0.5f, 1f);
        var descendants = new int[total];
        for (var position = popped - 1; position >= 0; position--)
        {
            var node = order[position];
            descendants[node]++;
            if (parents[node] >= 0)
            {
                descendants[parents[node]] += descendants[node];
            }
        }

        var veinStart = MathF.Log(VeinStart);
        var veinSpan = MathF.Log(Math.Clamp(total / NodesPerFullVein, FullVeinMinimum, FullVeinMaximum)) - veinStart;
        for (var node = 0; node < total; node++)
        {
            var parent = parents[node];
            steps[node] = parent >= 0 ? MathF.Max(arrival[node] - arrival[parent], StepFloor) : 1f;
            veins[node] = Math.Clamp((MathF.Log(MathF.Max(descendants[node], 1)) - veinStart) / veinSpan, 0f, 1f);
        }

        SoftenVeins(weights);

        for (var node = 0; node < total; node++)
        {
            arrival[node] /= halfShort;
        }
    }

    // A vein one node wide steps along its diagonals; half of each node's weight shared with its four neighbours rounds
    // the steps into a line a painter's interpolation draws smoothly.
    private void SoftenVeins(float[] scratch)
    {
        Array.Copy(veins, scratch, veins.Length);
        for (var row = 0; row < Rows; row++)
        {
            for (var column = 0; column < Columns; column++)
            {
                var node = row * Columns + column;
                var around = 0f;
                var count = 0;
                if (column > 0)
                {
                    around += scratch[node - 1];
                    count++;
                }

                if (column < Columns - 1)
                {
                    around += scratch[node + 1];
                    count++;
                }

                if (row > 0)
                {
                    around += scratch[node - Columns];
                    count++;
                }

                if (row < Rows - 1)
                {
                    around += scratch[node + Columns];
                    count++;
                }

                veins[node] = Math.Clamp(0.5f * scratch[node] + 0.5f * around / count, 0f, 1f);
            }
        }
    }

    private sealed class FrostHeap
    {
        private readonly float[] costs;
        private readonly int[] nodes;
        private int count;

        public FrostHeap(int capacity)
        {
            costs = new float[capacity];
            nodes = new int[capacity];
        }

        public void Push(float cost, int node)
        {
            if (count == costs.Length)
            {
                return;
            }

            var index = count++;
            while (index > 0)
            {
                var parent = (index - 1) / 2;
                if (costs[parent] <= cost)
                {
                    break;
                }

                costs[index] = costs[parent];
                nodes[index] = nodes[parent];
                index = parent;
            }

            costs[index] = cost;
            nodes[index] = node;
        }

        public bool TryPop(out float cost, out int node)
        {
            if (count == 0)
            {
                cost = 0f;
                node = -1;
                return false;
            }

            cost = costs[0];
            node = nodes[0];
            var lastCost = costs[--count];
            var lastNode = nodes[count];
            var index = 0;
            while (true)
            {
                var child = index * 2 + 1;
                if (child >= count)
                {
                    break;
                }

                if (child + 1 < count && costs[child + 1] < costs[child])
                {
                    child++;
                }

                if (costs[child] >= lastCost)
                {
                    break;
                }

                costs[index] = costs[child];
                nodes[index] = nodes[child];
                index = child;
            }

            costs[index] = lastCost;
            nodes[index] = lastNode;
            return true;
        }
    }
}

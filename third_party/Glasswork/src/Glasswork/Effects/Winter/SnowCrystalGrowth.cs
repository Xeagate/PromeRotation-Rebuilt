using System;

namespace Glasswork.Effects;

// Reiter's local cellular model of snow crystal growth ("A local cellular model for snow crystal growth", Chaos,
// Solitons and Fractals 23, 2005), written from the paper's description: a hexagonal grid of cells holding water, a cell
// frozen once it holds 1, a cell receptive when it or a neighbour is frozen. Each step the water outside the receptive
// cells diffuses (alpha), the receptive cells keep theirs and gain gamma from the surrounding vapour, and a cell that
// reaches 1 freezes. Beta is the vapour every cell starts with and the grid's edge keeps. Low beta grows plates and
// sectored plates; high beta with little gamma grows branching dendrites.
internal sealed class SnowCrystalGrowth
{
    private const float Frozen = 1f;

    private readonly int radius;
    private readonly int diameter;
    private readonly float[] water;
    private readonly float[] diffusing;
    private readonly bool[] frozen;
    private readonly bool[] receptive;
    private readonly int[] interior;
    private readonly int[] neighbourOffsets;

    public SnowCrystalGrowth(int radius)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(radius, 4);
        this.radius = radius;
        diameter = radius * 2 + 1;
        water = new float[diameter * diameter];
        diffusing = new float[diameter * diameter];
        frozen = new bool[diameter * diameter];
        receptive = new bool[diameter * diameter];
        neighbourOffsets = [1, -1, diameter, -diameter, 1 - diameter, diameter - 1];
        var cells = 0;
        for (var row = -radius; row <= radius; row++)
        {
            for (var column = -radius; column <= radius; column++)
            {
                if (HexDistance(column, row) < radius)
                {
                    cells++;
                }
            }
        }

        interior = new int[cells];
        var next = 0;
        for (var row = -radius; row <= radius; row++)
        {
            for (var column = -radius; column <= radius; column++)
            {
                if (HexDistance(column, row) < radius)
                {
                    interior[next++] = Index(column, row);
                }
            }
        }
    }

    public int Radius => radius;

    public int Steps { get; private set; }

    public int CrystalRadius { get; private set; }

    public static int HexDistance(int column, int row) => (Math.Abs(column) + Math.Abs(row) + Math.Abs(column + row)) / 2;

    public int Index(int column, int row) => column + radius + (row + radius) * diameter;

    public bool IsFrozen(int column, int row) => HexDistance(column, row) <= radius && frozen[Index(column, row)];

    public float Water(int column, int row) => HexDistance(column, row) <= radius ? water[Index(column, row)] : 0f;

    public void Grow(float alpha, float beta, float gamma, int reach, int maxSteps)
    {
        Array.Fill(water, beta);
        Array.Clear(frozen);
        var centre = Index(0, 0);
        water[centre] = Frozen;
        frozen[centre] = true;
        CrystalRadius = 0;
        Steps = 0;
        var halfAlpha = alpha * 0.5f;
        var sixth = 1f / 6f;
        Array.Copy(water, diffusing, water.Length);
        var cells = interior;
        var offsets = neighbourOffsets;
        while (Steps < maxSteps && CrystalRadius < reach)
        {
            for (var cell = 0; cell < cells.Length; cell++)
            {
                var index = cells[cell];
                var isReceptive = frozen[index] || frozen[index + offsets[0]] || frozen[index + offsets[1]] || frozen[index + offsets[2]] ||
                                  frozen[index + offsets[3]] || frozen[index + offsets[4]] || frozen[index + offsets[5]];
                receptive[index] = isReceptive;
                diffusing[index] = isReceptive ? 0f : water[index];
            }

            for (var cell = 0; cell < cells.Length; cell++)
            {
                var index = cells[cell];
                var own = diffusing[index];
                var around = diffusing[index + offsets[0]] + diffusing[index + offsets[1]] + diffusing[index + offsets[2]] +
                             diffusing[index + offsets[3]] + diffusing[index + offsets[4]] + diffusing[index + offsets[5]];
                var kept = receptive[index] ? water[index] + gamma : 0f;
                water[index] = own + halfAlpha * (around * sixth - own) + kept;
            }

            for (var cell = 0; cell < cells.Length; cell++)
            {
                var index = cells[cell];
                if (frozen[index] || water[index] < Frozen)
                {
                    continue;
                }

                frozen[index] = true;
                CrystalRadius = Math.Max(CrystalRadius, HexDistance(index % diameter - radius, index / diameter - radius));
            }

            Steps++;
        }
    }
}

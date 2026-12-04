using System;

namespace Glasswork.Effects;

/// <summary>
/// Aurora curtains hung over a background: how bright, how fast they fold and drift, where their lower edge hangs and
/// how tall they rise, how many curtains, the seed of their folds and their colours from the lower edge up. The
/// default draws nothing, because its intensity is 0; <see cref="WinterPresets.Aurora"/> gives a complete spec.
/// </summary>
public struct AuroraSpec
{
    /// <summary>0 to 1, the curtains' brightness; 0 draws nothing.</summary>
    public float Intensity;

    /// <summary>A multiplier on how fast the folds drift and the rays shimmer; 0 takes 1.</summary>
    public float Speed;

    /// <summary>Where the curtains' lower edge hangs, as a share of the rect's height from its top; 0 takes 0.45.</summary>
    public float Baseline;

    /// <summary>How tall the curtains rise above their lower edge, as a share of the rect's height; 0 takes 0.4.</summary>
    public float Height;

    /// <summary>Curtains, one behind another, 1 to 3; 0 takes 2.</summary>
    public int Curtains;

    /// <summary>The seed of the folds; the same seed always hangs the same curtains.</summary>
    public uint Seed;

    /// <summary>Up to three colours from the lower edge up; empty takes a green edge rising through teal into violet.</summary>
    public ReadOnlyMemory<Color> Colors;
}

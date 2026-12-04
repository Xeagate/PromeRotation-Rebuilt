using System;
using System.Numerics;

namespace Glasswork.Layout;

/// <summary>What a parent offers a node to size itself in: a length per axis in pixels, or null for no limit at all. A node may answer with any size; the proposal is what Fill takes, what Fraction is a fraction of and what text wraps to.</summary>
/// <param name="Width">The proposed width in pixels, or null when unconstrained.</param>
/// <param name="Height">The proposed height in pixels, or null when unconstrained.</param>
public readonly record struct SizeProposal(float? Width, float? Height)
{
    /// <summary>No limit on either axis.</summary>
    public static readonly SizeProposal Unconstrained = default;

    /// <summary>Both axes proposed from a size.</summary>
    public static SizeProposal Exactly(Vector2 size) => new(size.X, size.Y);

    /// <summary>The same proposal with another width.</summary>
    public SizeProposal WithWidth(float? width) => new(width, Height);

    /// <summary>The same proposal with another height.</summary>
    public SizeProposal WithHeight(float? height) => new(Width, height);

    /// <summary>The length proposed along an axis.</summary>
    public float? Along(Axis axis) => axis == Axis.Horizontal ? Width : Height;

    /// <summary>The same proposal with another length along an axis.</summary>
    public SizeProposal With(Axis axis, float? length) => axis == Axis.Horizontal ? WithWidth(length) : WithHeight(length);

    /// <summary>The proposal with padding taken off each axis, never below zero; an unconstrained axis stays unconstrained.</summary>
    public SizeProposal Inset(in Insets padding) => new(Shrink(Width, padding.Horizontal), Shrink(Height, padding.Vertical));

    private static float? Shrink(float? length, float amount) => length is { } value ? MathF.Max(0f, value - amount) : null;
}

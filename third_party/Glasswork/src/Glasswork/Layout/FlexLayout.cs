using System;
using System.Numerics;

namespace Glasswork.Layout;

/// <summary>
/// The proposal-based flex solver behind every surface. A measure pass asks each node what size it wants for a proposed
/// size, leaves through an <see cref="ILeafMeasurer"/> and containers from their children; an arrange pass then places
/// the children by <see cref="Justify"/>, <see cref="Align"/> and, for absolute children, <see cref="Anchor"/>. Styles
/// are logical and are scaled inside; every rect comes back in pixels relative to the root at (0, 0) with its edges
/// snapped to whole pixels, so adjacent children stay adjacent. Nothing here allocates: the caller owns every array and
/// the output spans double as scratch while solving.
/// </summary>
public static class FlexLayout
{
    // A fill child is measured again only when its share moved by more than this, so an edge computed two ways a few
    // ulps apart never re-measures a subtree every frame.
    private const float ShareTolerance = 1f / 64f;

    /// <summary>
    /// Solves one tree. Arrays are indexed by node; a child list is <paramref name="firstChild"/>[node] followed by
    /// <paramref name="nextSibling"/> links until -1. <paramref name="styles"/> are logical and are multiplied by
    /// <paramref name="scale"/> inside. Leaves (no children and <paramref name="isLeaf"/>) are measured through
    /// <paramref name="measurer"/> with pixel proposals; containers without children measure as their padding plus their
    /// Pixels dimensions. The root is proposed <paramref name="sizePixels"/>. <paramref name="scrollOffsets"/>[node], in
    /// pixels, shifts the in-flow children of a scroll container; it may be empty when nothing scrolls.
    /// <paramref name="rects"/> receives every node's rect in pixels relative to the root's origin;
    /// <paramref name="contentSizes"/> receives the size every node's content wants, a leaf's measured size or a
    /// container's children plus padding, which for a scroll container is its full scrollable extent.
    /// </summary>
    public static void Solve(ReadOnlySpan<LayoutStyle> styles, ReadOnlySpan<bool> isLeaf, ReadOnlySpan<int> firstChild, ReadOnlySpan<int> nextSibling,
        int root, Vector2 sizePixels, float scale, ILeafMeasurer measurer, ReadOnlySpan<Vector2> scrollOffsets, Span<Rect> rects, Span<Vector2> contentSizes)
    {
        ArgumentNullException.ThrowIfNull(measurer);
        var solver = new Solver(styles, isLeaf, firstChild, nextSibling, scrollOffsets, rects, contentSizes, measurer, scale);
        var size = solver.Measure(root, SizeProposal.Exactly(sizePixels), Hugging.None);
        solver.Arrange(root, Rect.FromSize(styles[root].Offset * scale, size), Hugging.None);
    }

    /// <summary>
    /// The measure pass alone: the size in pixels, unrounded, that <paramref name="node"/> wants for a pixel
    /// <paramref name="proposal"/>, for tests and for a host asking how tall a tree wants to be. The inputs are those of
    /// <see cref="Solve"/>; <paramref name="root"/> and <paramref name="sizePixels"/> are not used, and the subtree's
    /// measured sizes are written into <paramref name="rects"/> and <paramref name="contentSizes"/> as scratch.
    /// </summary>
    public static Vector2 Measure(ReadOnlySpan<LayoutStyle> styles, ReadOnlySpan<bool> isLeaf, ReadOnlySpan<int> firstChild, ReadOnlySpan<int> nextSibling,
        int root, Vector2 sizePixels, float scale, ILeafMeasurer measurer, ReadOnlySpan<Vector2> scrollOffsets, Span<Rect> rects, Span<Vector2> contentSizes,
        int node, in SizeProposal proposal)
    {
        ArgumentNullException.ThrowIfNull(measurer);
        var solver = new Solver(styles, isLeaf, firstChild, nextSibling, scrollOffsets, rects, contentSizes, measurer, scale);
        return solver.Measure(node, proposal, Hugging.None);
    }

    // The axes on which a node sizes itself to its children rather than to its proposal: an absolute node on its Auto
    // axes, and every Auto container below it on the axes its parent hugs, so a card hugs its content however deeply
    // the content nests. A container with a set length on an axis ends the hugging there for its subtree.
    private readonly struct Hugging
    {
        public static readonly Hugging None = default;

        private readonly bool width;
        private readonly bool height;

        private Hugging(bool width, bool height)
        {
            this.width = width;
            this.height = height;
        }

        public static Hugging Of(in LayoutStyle style, Hugging parent) => new(
            style.Width.Kind == DimensionKind.Auto && (style.Absolute || parent.width),
            style.Height.Kind == DimensionKind.Auto && (style.Absolute || parent.height));

        public bool Along(Axis axis) => axis == Axis.Horizontal ? width : height;
    }

    private readonly ref struct Solver
    {
        private readonly ReadOnlySpan<LayoutStyle> styles;
        private readonly ReadOnlySpan<bool> isLeaf;
        private readonly ReadOnlySpan<int> firstChild;
        private readonly ReadOnlySpan<int> nextSibling;
        private readonly ReadOnlySpan<Vector2> scrollOffsets;
        private readonly Span<Rect> rects;
        private readonly Span<Vector2> contentSizes;
        private readonly ILeafMeasurer measurer;
        private readonly float scale;

        public Solver(ReadOnlySpan<LayoutStyle> styles, ReadOnlySpan<bool> isLeaf, ReadOnlySpan<int> firstChild, ReadOnlySpan<int> nextSibling,
            ReadOnlySpan<Vector2> scrollOffsets, Span<Rect> rects, Span<Vector2> contentSizes, ILeafMeasurer measurer, float scale)
        {
            this.styles = styles;
            this.isLeaf = isLeaf;
            this.firstChild = firstChild;
            this.nextSibling = nextSibling;
            this.scrollOffsets = scrollOffsets;
            this.rects = rects;
            this.contentSizes = contentSizes;
            this.measurer = measurer;
            this.scale = scale;
        }

        public Vector2 Measure(int node, in SizeProposal proposal, Hugging parent)
        {
            ref readonly var style = ref styles[node];
            var padding = style.Padding.Scaled(scale);
            var constrained = new SizeProposal(
                Constrain(proposal.Width, in style.Width, style.MinWidth, style.MaxWidth),
                Constrain(proposal.Height, in style.Height, style.MinHeight, style.MaxHeight));
            var content = firstChild[node] < 0
                ? MeasureEmpty(node, constrained.Inset(padding), padding)
                : MeasureChildren(node, in style, constrained, padding, Hugging.Of(in style, parent));
            var size = new Vector2(
                Resolve(content.X, proposal.Width, in style.Width, style.MinWidth, style.MaxWidth),
                Resolve(content.Y, proposal.Height, in style.Height, style.MinHeight, style.MaxHeight));
            rects[node] = Rect.FromSize(Vector2.Zero, size);
            return size;
        }

        public void Arrange(int node, Rect rect, Hugging parent)
        {
            rects[node] = Snap(rect);
            if (firstChild[node] < 0)
            {
                return;
            }

            ref readonly var style = ref styles[node];
            ArrangeFlow(node, in style, InnerBox(rect, style.Padding.Scaled(scale)), Hugging.Of(in style, parent));
            ArrangeAbsolute(node, rect);
        }

        private Vector2 MeasureEmpty(int node, in SizeProposal inner, in Insets padding)
        {
            var content = isLeaf[node]
                ? Vector2.Max(Vector2.Zero, measurer.Measure(node, inner)) + padding.Size
                : padding.Size;
            contentSizes[node] = content;
            return content;
        }

        private Vector2 MeasureChildren(int node, in LayoutStyle style, in SizeProposal constrained, in Insets padding, Hugging hugging)
        {
            var mainAxis = style.Axis;
            var crossAxis = Opposite(mainAxis);
            var inner = constrained.Inset(padding);
            var proposed = style.ScrollAxis is { } scrollAxis ? inner.With(scrollAxis, null) : inner;
            var mainProposal = proposed.Along(mainAxis);
            var crossProposal = proposed.Along(crossAxis);
            var fixedLength = 0f;
            var widest = 0f;
            var totalWeight = 0f;
            var inFlowCount = 0;
            for (var child = firstChild[node]; child >= 0; child = nextSibling[child])
            {
                ref readonly var childStyle = ref styles[child];
                if (childStyle.Absolute)
                {
                    continue;
                }

                inFlowCount++;
                var mainDimension = DimensionAlong(in childStyle, mainAxis);
                if (mainDimension.IsFill)
                {
                    totalWeight += MathF.Max(0f, mainDimension.Value);
                    continue;
                }

                var childMain = mainDimension.Kind == DimensionKind.Auto ? null : mainProposal;
                var size = Measure(child, MakeProposal(mainAxis, childMain, crossProposal), hugging);
                fixedLength += Along(size, mainAxis);
                widest = MathF.Max(widest, Along(size, crossAxis));
            }

            var gaps = Gaps(style.Spacing * scale, inFlowCount);
            var remainder = mainProposal is { } mainLength ? MathF.Max(0f, mainLength - fixedLength - gaps) : 0f;
            var fillLength = 0f;
            for (var child = firstChild[node]; child >= 0; child = nextSibling[child])
            {
                ref readonly var childStyle = ref styles[child];
                var mainDimension = DimensionAlong(in childStyle, mainAxis);
                if (childStyle.Absolute || !mainDimension.IsFill)
                {
                    continue;
                }

                float? share = mainProposal.HasValue ? Share(remainder, mainDimension.Value, totalWeight) : null;
                var size = Measure(child, MakeProposal(mainAxis, share, crossProposal), hugging);
                fillLength += Along(size, mainAxis);
                widest = MathF.Max(widest, Along(size, crossAxis));
            }

            var extent = fixedLength + fillLength + gaps;
            var hugged = MakeSize(mainAxis, extent, widest) + padding.Size;
            contentSizes[node] = hugged;
            if (style.Absolute)
            {
                return hugged;
            }

            var ownMain = hugging.Along(mainAxis) ? Along(hugged, mainAxis) : constrained.Along(mainAxis) ?? Along(hugged, mainAxis);
            var ownCross = hugging.Along(crossAxis) ? Along(hugged, crossAxis) : constrained.Along(crossAxis) ?? Along(hugged, crossAxis);
            return MakeSize(mainAxis, ownMain, ownCross);
        }

        private void ArrangeFlow(int node, in LayoutStyle style, Rect inner, Hugging hugging)
        {
            var mainAxis = style.Axis;
            var crossAxis = Opposite(mainAxis);
            var innerMain = Along(inner.Size, mainAxis);
            var innerCross = Along(inner.Size, crossAxis);
            var spacing = style.Spacing * scale;
            var fixedLength = 0f;
            var totalWeight = 0f;
            var inFlowCount = 0;
            var hasFill = false;
            for (var child = firstChild[node]; child >= 0; child = nextSibling[child])
            {
                ref readonly var childStyle = ref styles[child];
                if (childStyle.Absolute)
                {
                    continue;
                }

                inFlowCount++;
                var mainDimension = DimensionAlong(in childStyle, mainAxis);
                if (mainDimension.IsFill)
                {
                    totalWeight += MathF.Max(0f, mainDimension.Value);
                    hasFill = true;
                    continue;
                }

                fixedLength += Along(rects[child].Size, mainAxis);
            }

            var gaps = Gaps(spacing, inFlowCount);
            var scrollsAlongMain = style.ScrollAxis == mainAxis;
            var fillLength = hasFill
                ? ShareFills(node, mainAxis, MathF.Max(0f, innerMain - fixedLength - gaps), totalWeight, innerCross, !scrollsAlongMain, hugging)
                : 0f;
            var free = innerMain - fixedLength - fillLength - gaps;
            if (scrollsAlongMain)
            {
                free = MathF.Max(0f, free);
            }

            var (lead, extraGap) = hasFill ? (0f, 0f) : Distribute(style.Justify, free, inFlowCount);
            var shift = style.ScrollAxis.HasValue && node < scrollOffsets.Length ? -scrollOffsets[node] : Vector2.Zero;
            var position = Along(inner.Min, mainAxis) + lead;
            var crossStart = Along(inner.Min, crossAxis);
            for (var child = firstChild[node]; child >= 0; child = nextSibling[child])
            {
                ref readonly var childStyle = ref styles[child];
                if (childStyle.Absolute)
                {
                    continue;
                }

                var measured = rects[child].Size;
                var mainSize = Along(measured, mainAxis);
                var crossSize = CrossSize(in childStyle, style.Align, crossAxis, innerCross, Along(measured, crossAxis));
                var crossPosition = crossStart + AlignOffset(style.Align, innerCross, crossSize);
                var childRect = Rect.FromSize(MakeSize(mainAxis, position, crossPosition), MakeSize(mainAxis, mainSize, crossSize));
                Arrange(child, childRect.Translate(shift + childStyle.Offset * scale), hugging);
                position += mainSize + spacing + extraGap;
            }
        }

        private float ShareFills(int node, Axis mainAxis, float remainder, float totalWeight, float innerCross, bool reshare, Hugging hugging)
        {
            var measuredLength = MeasuredFillLength(node, mainAxis);
            if (!reshare || MathF.Abs(measuredLength - remainder) <= ShareTolerance)
            {
                return measuredLength;
            }

            var fillLength = 0f;
            for (var child = firstChild[node]; child >= 0; child = nextSibling[child])
            {
                ref readonly var childStyle = ref styles[child];
                var mainDimension = DimensionAlong(in childStyle, mainAxis);
                if (childStyle.Absolute || !mainDimension.IsFill)
                {
                    continue;
                }

                var share = Share(remainder, mainDimension.Value, totalWeight);
                if (MathF.Abs(share - Along(rects[child].Size, mainAxis)) > ShareTolerance)
                {
                    Measure(child, MakeProposal(mainAxis, share, innerCross), hugging);
                }

                fillLength += Along(rects[child].Size, mainAxis);
            }

            return fillLength;
        }

        private float MeasuredFillLength(int node, Axis mainAxis)
        {
            var length = 0f;
            for (var child = firstChild[node]; child >= 0; child = nextSibling[child])
            {
                ref readonly var childStyle = ref styles[child];
                if (!childStyle.Absolute && DimensionAlong(in childStyle, mainAxis).IsFill)
                {
                    length += Along(rects[child].Size, mainAxis);
                }
            }

            return length;
        }

        private void ArrangeAbsolute(int node, Rect box)
        {
            for (var child = firstChild[node]; child >= 0; child = nextSibling[child])
            {
                ref readonly var childStyle = ref styles[child];
                if (!childStyle.Absolute)
                {
                    continue;
                }

                var size = Measure(child, SizeProposal.Exactly(box.Size), Hugging.None);
                var anchor = (int)childStyle.Anchor;
                var slack = box.Size - size;
                var position = box.Min + new Vector2(slack.X * (anchor % 3) * 0.5f, slack.Y * (anchor / 3) * 0.5f);
                Arrange(child, Rect.FromSize(position, size).Translate(childStyle.Offset * scale), Hugging.None);
            }
        }

        private float? Constrain(float? proposal, in Dimension dimension, float minimum, float maximum)
        {
            var low = ScaleLimit(minimum);
            var high = ScaleLimit(maximum);
            switch (dimension.Kind)
            {
                case DimensionKind.Pixels:
                    return Clamp(dimension.Value * scale, low, high);
                case DimensionKind.Fraction when proposal is { } whole:
                    return Clamp(whole * dimension.Value, low, high);
                default:
                    if (proposal is { } length)
                    {
                        return Clamp(length, low, high);
                    }

                    return float.IsFinite(high) ? Clamp(high, low, high) : null;
            }
        }

        private float Resolve(float content, float? proposal, in Dimension dimension, float minimum, float maximum)
        {
            var length = dimension.Kind switch
            {
                DimensionKind.Pixels => dimension.Value * scale,
                DimensionKind.Fraction when proposal is { } whole => whole * dimension.Value,
                DimensionKind.Fill when proposal is { } whole => whole,
                _ => content,
            };
            return Clamp(length, ScaleLimit(minimum), ScaleLimit(maximum));
        }

        private float CrossSize(in LayoutStyle childStyle, Align align, Axis crossAxis, float innerCross, float measured)
        {
            if (align != Align.Stretch)
            {
                return measured;
            }

            var kind = DimensionAlong(in childStyle, crossAxis).Kind;
            if (kind != DimensionKind.Auto && kind != DimensionKind.Fill)
            {
                return measured;
            }

            return Clamp(innerCross, ScaleLimit(MinimumAlong(in childStyle, crossAxis)), ScaleLimit(MaximumAlong(in childStyle, crossAxis)));
        }

        private float ScaleLimit(float limit) => float.IsFinite(limit) ? limit * scale : limit;

        private static float Share(float remainder, float weight, float totalWeight) =>
            totalWeight > 0f ? remainder * MathF.Max(0f, weight) / totalWeight : 0f;

        private static (float Lead, float ExtraGap) Distribute(Justify justify, float free, int count)
        {
            if (count == 0)
            {
                return (0f, 0f);
            }

            return justify switch
            {
                Justify.Center => (free * 0.5f, 0f),
                Justify.End => (free, 0f),
                Justify.SpaceBetween when free > 0f && count > 1 => (0f, free / (count - 1)),
                Justify.SpaceAround when free > 0f => (free / count * 0.5f, free / count),
                Justify.SpaceAround => (free * 0.5f, 0f),
                Justify.SpaceEvenly when free > 0f => (free / (count + 1), free / (count + 1)),
                Justify.SpaceEvenly => (free * 0.5f, 0f),
                _ => (0f, 0f),
            };
        }

        private static float AlignOffset(Align align, float innerCross, float size) => align switch
        {
            Align.Center => (innerCross - size) * 0.5f,
            Align.End => innerCross - size,
            _ => 0f,
        };

        private static float Clamp(float value, float minimum, float maximum) =>
            MathF.Max(0f, MathF.Max(minimum, MathF.Min(value, maximum)));

        private static float Gaps(float spacing, int count) => count > 1 ? spacing * (count - 1) : 0f;

        private static Axis Opposite(Axis axis) => axis == Axis.Horizontal ? Axis.Vertical : Axis.Horizontal;

        private static float Along(Vector2 size, Axis axis) => axis == Axis.Horizontal ? size.X : size.Y;

        private static Vector2 MakeSize(Axis mainAxis, float main, float cross) =>
            mainAxis == Axis.Horizontal ? new Vector2(main, cross) : new Vector2(cross, main);

        private static SizeProposal MakeProposal(Axis mainAxis, float? main, float? cross) =>
            mainAxis == Axis.Horizontal ? new SizeProposal(main, cross) : new SizeProposal(cross, main);

        private static Dimension DimensionAlong(in LayoutStyle style, Axis axis) => axis == Axis.Horizontal ? style.Width : style.Height;

        private static float MinimumAlong(in LayoutStyle style, Axis axis) => axis == Axis.Horizontal ? style.MinWidth : style.MinHeight;

        private static float MaximumAlong(in LayoutStyle style, Axis axis) => axis == Axis.Horizontal ? style.MaxWidth : style.MaxHeight;

        private static Rect InnerBox(Rect rect, in Insets padding)
        {
            var min = rect.Min + new Vector2(padding.Left, padding.Top);
            var max = Vector2.Max(min, rect.Max - new Vector2(padding.Right, padding.Bottom));
            return new Rect(min, max);
        }

        private static Rect Snap(Rect rect) => new(Round(rect.Min), Round(rect.Max));

        private static Vector2 Round(Vector2 point) => new(MathF.Floor(point.X + 0.5f), MathF.Floor(point.Y + 0.5f));
    }
}
